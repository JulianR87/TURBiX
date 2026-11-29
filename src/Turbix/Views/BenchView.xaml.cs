using System.Windows.Controls;

namespace Turbix.Views
{
    public partial class BenchView : UserControl
    {
        public BenchView()
        {
            InitializeComponent();
        }

        /// <summary>Para las capturas de documentación: muestra el final de la tabla de resultados.</summary>
        public void ScrollResultsToEnd() => ResultsScroll.ScrollToEnd();
    }
}
