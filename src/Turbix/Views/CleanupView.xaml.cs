using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Turbix.Localization;

namespace Turbix.Views
{
    public partial class CleanupView : UserControl
    {
        public CleanupView()
        {
            InitializeComponent();
        }

        /// <summary>Cambia de pestaña: «clean» o «space».</summary>
        public void ShowTab(string tab)
        {
            if (tab == "space") TabSpaceButton.IsChecked = true;
            else TabCleanButton.IsChecked = true;
        }

        private void OnTab(object sender, RoutedEventArgs e)
        {
            if (TabClean == null || TabSpace == null) return;
            bool space = ReferenceEquals(sender, TabSpaceButton);
            TabSpace.Visibility = space ? Visibility.Visible : Visibility.Collapsed;
            TabClean.Visibility = space ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    /// <summary>Número con su texto en singular o plural: ConverterParameter es la clave del plural (L.P).</summary>
    public sealed class CleanupPluralConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            long n = value is IConvertible c ? c.ToInt64(CultureInfo.InvariantCulture) : 0;
            return L.P(parameter as string, n);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
