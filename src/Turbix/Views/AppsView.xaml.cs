using System.Windows;
using System.Windows.Controls;

namespace Turbix.Views
{
    public partial class AppsView : UserControl
    {
        public AppsView()
        {
            InitializeComponent();
        }

        /// <summary>Cambia de pestaña: «store», «programs» o «features».</summary>
        public void ShowTab(string tab)
        {
            if (tab == "programs") TabProgramsButton.IsChecked = true;
            else if (tab == "features") TabFeaturesButton.IsChecked = true;
            else TabStoreButton.IsChecked = true;
        }

        private void OnTab(object sender, RoutedEventArgs e)
        {
            if (TabStore == null || TabPrograms == null || TabFeatures == null) return;
            TabStore.Visibility = ReferenceEquals(sender, TabStoreButton) ? Visibility.Visible : Visibility.Collapsed;
            TabPrograms.Visibility = ReferenceEquals(sender, TabProgramsButton) ? Visibility.Visible : Visibility.Collapsed;
            bool features = ReferenceEquals(sender, TabFeaturesButton);
            TabFeatures.Visibility = features ? Visibility.Visible : Visibility.Collapsed;
            if (features && DataContext is ViewModels.MainViewModel vm) vm.EnsureFeaturesLoaded();
        }
    }
}
