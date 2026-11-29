using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Turbix.Core
{
    public sealed class GpuBenchResult
    {
        public double Fps { get; set; }
        public string Adapter { get; set; }
        public long VideoMemory { get; set; }

        /// <summary>true si Windows dibujó con el procesador (sin controlador de gráfica, máquinas virtuales): no mide la gráfica.</summary>
        public bool Software { get; set; }
        public string Error { get; set; }
        public bool Ok => Error == null && Fps > 0;
    }

    /// <summary>
    /// Prueba de la gráfica con Direct3D 11 (incluido en Windows 10 y 11): dibuja fuera de pantalla, a
    /// 1920×1080, una imagen con un cálculo pesado por píxel y cuenta cuántas por segundo termina.
    ///
    /// Corre en un proceso aparte (<c>TURBiX.exe --bench-gpu archivo</c>): si el controlador de la gráfica
    /// falla, se cae ese proceso y no TURBiX, y la prueba queda como «sin dato».
    /// </summary>
    public static class GpuBench
    {
        public const string Arg = "--bench-gpu";
        private const int Width = 1920, Height = 1080, WarmupMs = 800, MeasureMs = 4000, Batch = 4;

        // ------------------------------------------------------------------ lado del programa principal

        public static GpuBenchResult RunInChildProcess()
        {
            string output = Path.Combine(Path.GetTempPath(), "turbix-gpu-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".txt");
            try
            {
                string exe = Process.GetCurrentProcess().MainModule.FileName;
                using (var p = Process.Start(new ProcessStartInfo(exe, Arg + " \"" + output + "\"") { UseShellExecute = false, CreateNoWindow = true }))
                {
                    if (!p.WaitForExit(40000))
                    {
                        try { p.Kill(); } catch { }
                        return new GpuBenchResult { Error = "timeout" };
                    }
                }
                if (!File.Exists(output)) return new GpuBenchResult { Error = "crash" };
                return Parse(File.ReadAllText(output, Encoding.UTF8));
            }
            catch (Exception ex)
            {
                return new GpuBenchResult { Error = ex.Message };
            }
            finally
            {
                try { File.Delete(output); } catch { }
            }
        }

        private static GpuBenchResult Parse(string text)
        {
            var parts = (text ?? string.Empty).Split('\n');
            if (parts.Length < 5 || parts[0] != "ok")
                return new GpuBenchResult { Error = parts.Length > 1 ? parts[1] : "error" };
            double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double fps);
            long.TryParse(parts[3], out long memory);
            return new GpuBenchResult { Fps = fps, Adapter = parts[2], VideoMemory = memory, Software = parts[4] == "1" };
        }

        // ------------------------------------------------------------------ lado del proceso de prueba

        /// <summary>Punto de entrada de <c>--bench-gpu</c>: mide y deja el resultado en el archivo.</summary>
        public static void RunToFile(string output)
        {
            GpuBenchResult r;
            try { r = Measure(); }
            catch (Exception ex) { r = new GpuBenchResult { Error = ex.GetType().Name + ": " + ex.Message }; }
            try
            {
                string text = r.Error != null
                    ? "error\n" + r.Error.Replace('\n', ' ')
                    : string.Join("\n", "ok", r.Fps.ToString("R", CultureInfo.InvariantCulture), (r.Adapter ?? "").Replace('\n', ' '),
                        r.VideoMemory.ToString(CultureInfo.InvariantCulture), r.Software ? "1" : "0");
                File.WriteAllText(output, text, Encoding.UTF8);
            }
            catch
            {
                // sin archivo, el programa principal lo toma como «sin dato»
            }
        }

        private const string Shader = @"
float4 VS(uint id : SV_VertexID) : SV_Position
{
    float2 p = float2((id << 1) & 2, id & 2);
    return float4(p * float2(2, -2) + float2(-1, 1), 0, 1);
}

float4 PS(float4 pos : SV_Position) : SV_Target
{
    float2 uv = pos.xy / float2(1920.0, 1080.0);
    float2 p = uv * 6.0;
    float3 col = 0;
    for (int i = 0; i < 96; i++)
    {
        p = float2(sin(p.y * 1.3 + i * 0.37) + cos(p.x * 0.7), cos(p.x * 1.1 - i * 0.21) + sin(p.y * 0.9)) * 1.7 + uv;
        col += float3(abs(sin(p.x)), abs(cos(p.y)), abs(sin(p.x + p.y))) * 0.01;
    }
    return float4(col, 1);
}";

        private static GpuBenchResult Measure()
        {
            var result = new GpuBenchResult();
            IntPtr device = IntPtr.Zero, context = IntPtr.Zero, texture = IntPtr.Zero, target = IntPtr.Zero;
            IntPtr vsBlob = IntPtr.Zero, psBlob = IntPtr.Zero, vs = IntPtr.Zero, ps = IntPtr.Zero, query = IntPtr.Zero;
            try
            {
                int hr = D3D11CreateDevice(IntPtr.Zero, D3D_DRIVER_TYPE_HARDWARE, IntPtr.Zero, 0, IntPtr.Zero, 0, D3D11_SDK_VERSION,
                    out device, out _, out context);
                if (hr < 0 || device == IntPtr.Zero || context == IntPtr.Zero) return Fail("D3D11CreateDevice", hr);

                ReadAdapter(device, result);

                vsBlob = Compile("VS", "vs_4_0");
                psBlob = Compile("PS", "ps_4_0");
                if (vsBlob == IntPtr.Zero || psBlob == IntPtr.Zero) return Fail("D3DCompile", -1);

                var desc = new TEXTURE2D_DESC
                {
                    Width = Width, Height = Height, MipLevels = 1, ArraySize = 1, Format = DXGI_FORMAT_R8G8B8A8_UNORM,
                    SampleCount = 1, SampleQuality = 0, Usage = 0, BindFlags = D3D11_BIND_RENDER_TARGET,
                };
                hr = Fn<CreateTexture2DFn>(device, 5)(device, ref desc, IntPtr.Zero, out texture);
                if (hr < 0) return Fail("CreateTexture2D", hr);
                hr = Fn<CreateViewFn>(device, 9)(device, texture, IntPtr.Zero, out target);
                if (hr < 0) return Fail("CreateRenderTargetView", hr);

                hr = Fn<CreateShaderFn>(device, 12)(device, BlobPointer(vsBlob), BlobSize(vsBlob), IntPtr.Zero, out vs);
                if (hr < 0) return Fail("CreateVertexShader", hr);
                hr = Fn<CreateShaderFn>(device, 15)(device, BlobPointer(psBlob), BlobSize(psBlob), IntPtr.Zero, out ps);
                if (hr < 0) return Fail("CreatePixelShader", hr);

                var queryDesc = new QUERY_DESC { Query = D3D11_QUERY_EVENT };
                hr = Fn<CreateQueryFn>(device, 24)(device, ref queryDesc, out query);
                if (hr < 0) return Fail("CreateQuery", hr);

                var targets = new[] { target };
                Fn<OMSetRenderTargetsFn>(context, 33)(context, 1, targets, IntPtr.Zero);
                var viewport = new VIEWPORT { Width = Width, Height = Height, MaxDepth = 1 };
                Fn<RSSetViewportsFn>(context, 44)(context, 1, ref viewport);
                Fn<SetTopologyFn>(context, 24)(context, D3D11_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
                Fn<SetShaderFn>(context, 11)(context, vs, IntPtr.Zero, 0);
                Fn<SetShaderFn>(context, 9)(context, ps, IntPtr.Zero, 0);

                var draw = Fn<DrawFn>(context, 13);
                var end = Fn<AsyncFn>(context, 28);
                var getData = Fn<GetDataFn>(context, 29);

                // Dibuja una tanda y espera a que la gráfica la termine de verdad (si no, solo se mediría la cola de órdenes).
                bool Frame()
                {
                    for (int i = 0; i < Batch; i++) draw(context, 3, 0);
                    end(context, query);
                    var wait = Stopwatch.StartNew();
                    while (true)
                    {
                        int r = getData(context, query, out int done, 4, 0);
                        if (r < 0) return false;
                        if (r == 0) return true;
                        if (wait.ElapsedMilliseconds > 15000) return false;
                        Thread.SpinWait(50);
                    }
                }

                var sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < WarmupMs)
                    if (!Frame()) return Fail("GetData", -1);

                long frames = 0;
                sw.Restart();
                while (sw.ElapsedMilliseconds < MeasureMs)
                {
                    if (!Frame()) return Fail("GetData", -1);
                    frames += Batch;
                }
                sw.Stop();
                result.Fps = frames / sw.Elapsed.TotalSeconds;
                return result;
            }
            finally
            {
                foreach (var obj in new[] { query, ps, vs, psBlob, vsBlob, target, texture, context, device })
                    if (obj != IntPtr.Zero) Marshal.Release(obj);
            }

            GpuBenchResult Fail(string step, int code)
            {
                result.Error = step + " 0x" + code.ToString("X8");
                return result;
            }
        }

        /// <summary>Nombre y memoria de la gráfica que Windows eligió para dibujar.</summary>
        private static void ReadAdapter(IntPtr device, GpuBenchResult result)
        {
            IntPtr dxgiDevice = IntPtr.Zero, adapter = IntPtr.Zero;
            try
            {
                var iid = new Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c");   // IDXGIDevice
                if (Marshal.QueryInterface(device, ref iid, out dxgiDevice) < 0 || dxgiDevice == IntPtr.Zero) return;
                if (Fn<GetAdapterFn>(dxgiDevice, 7)(dxgiDevice, out adapter) < 0 || adapter == IntPtr.Zero) return;
                if (Fn<GetDescFn>(adapter, 8)(adapter, out var desc) < 0) return;
                result.Adapter = desc.Description;
                result.VideoMemory = (long)desc.DedicatedVideoMemory.ToUInt64();
                // «Microsoft Basic Render Driver»: Windows dibuja con el procesador.
                result.Software = desc.VendorId == 0x1414 && desc.DeviceId == 0x8C;
            }
            catch
            {
                // el nombre es informativo
            }
            finally
            {
                if (adapter != IntPtr.Zero) Marshal.Release(adapter);
                if (dxgiDevice != IntPtr.Zero) Marshal.Release(dxgiDevice);
            }
        }

        private static IntPtr Compile(string entry, string profile)
        {
            byte[] source = Encoding.ASCII.GetBytes(Shader);
            int hr = D3DCompile(source, (UIntPtr)source.Length, null, IntPtr.Zero, IntPtr.Zero, entry, profile, 0, 0, out IntPtr code, out IntPtr errors);
            if (errors != IntPtr.Zero) Marshal.Release(errors);
            return hr < 0 ? IntPtr.Zero : code;
        }

        private static IntPtr BlobPointer(IntPtr blob) => Fn<BlobPointerFn>(blob, 3)(blob);
        private static UIntPtr BlobSize(IntPtr blob) => Fn<BlobSizeFn>(blob, 4)(blob);

        /// <summary>Método número <paramref name="index"/> de un objeto COM, leído de su tabla de funciones.</summary>
        private static T Fn<T>(IntPtr obj, int index) where T : class
        {
            IntPtr vtable = Marshal.ReadIntPtr(obj);
            IntPtr method = Marshal.ReadIntPtr(vtable, index * IntPtr.Size);
            return (T)(object)Marshal.GetDelegateForFunctionPointer(method, typeof(T));
        }

        // ------------------------------------------------------------------ Direct3D 11

        private const int D3D_DRIVER_TYPE_HARDWARE = 1, D3D11_SDK_VERSION = 7;
        private const uint DXGI_FORMAT_R8G8B8A8_UNORM = 28, D3D11_BIND_RENDER_TARGET = 0x20;
        private const int D3D11_QUERY_EVENT = 0, D3D11_PRIMITIVE_TOPOLOGY_TRIANGLELIST = 4;

        [StructLayout(LayoutKind.Sequential)]
        private struct TEXTURE2D_DESC
        {
            public uint Width, Height, MipLevels, ArraySize, Format, SampleCount, SampleQuality, Usage, BindFlags, CPUAccessFlags, MiscFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct QUERY_DESC
        {
            public int Query;
            public uint MiscFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct VIEWPORT
        {
            public float TopLeftX, TopLeftY, Width, Height, MinDepth, MaxDepth;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct ADAPTER_DESC
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
            public uint VendorId, DeviceId, SubSysId, Revision;
            public UIntPtr DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
            public long AdapterLuid;
        }

        [DllImport("d3d11.dll")]
        private static extern int D3D11CreateDevice(IntPtr adapter, int driverType, IntPtr software, uint flags, IntPtr featureLevels,
            uint featureLevelCount, uint sdkVersion, out IntPtr device, out int featureLevel, out IntPtr context);

        [DllImport("d3dcompiler_47.dll", CharSet = CharSet.Ansi)]
        private static extern int D3DCompile(byte[] source, UIntPtr sourceSize, string sourceName, IntPtr defines, IntPtr include,
            string entryPoint, string target, uint flags1, uint flags2, out IntPtr code, out IntPtr errors);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int CreateTexture2DFn(IntPtr self, ref TEXTURE2D_DESC desc, IntPtr initialData, out IntPtr texture);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int CreateViewFn(IntPtr self, IntPtr resource, IntPtr desc, out IntPtr view);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int CreateShaderFn(IntPtr self, IntPtr bytecode, UIntPtr length, IntPtr classLinkage, out IntPtr shader);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int CreateQueryFn(IntPtr self, ref QUERY_DESC desc, out IntPtr query);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate void OMSetRenderTargetsFn(IntPtr self, uint count, [In] IntPtr[] views, IntPtr depthStencil);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate void RSSetViewportsFn(IntPtr self, uint count, ref VIEWPORT viewport);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate void SetTopologyFn(IntPtr self, int topology);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate void SetShaderFn(IntPtr self, IntPtr shader, IntPtr classInstances, uint count);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate void DrawFn(IntPtr self, uint vertexCount, uint startVertex);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate void AsyncFn(IntPtr self, IntPtr async);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetDataFn(IntPtr self, IntPtr async, out int data, uint size, uint flags);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetAdapterFn(IntPtr self, out IntPtr adapter);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetDescFn(IntPtr self, out ADAPTER_DESC desc);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate IntPtr BlobPointerFn(IntPtr self);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate UIntPtr BlobSizeFn(IntPtr self);
    }
}
