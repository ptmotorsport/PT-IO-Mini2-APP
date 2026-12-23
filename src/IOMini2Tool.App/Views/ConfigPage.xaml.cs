using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using IOMini2Tool.ViewModels;

namespace IOMini2Tool.Views;

public partial class ConfigPage : Page
{
    public ConfigPage()
    {
        InitializeComponent();
    }

    private async void OutputFrequency_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is not TextBox { Tag: OutputConfigItem item } editor || DataContext is not ConfigViewModel { IsConnected: true } vm)
            return;

        if (int.TryParse(editor.Text, out int frequency))
            await vm.SetOutputFrequencyAsync(item, frequency);
        else
            MessageBox.Show("Enter 1 to 20,000 whole Hz. Use duty for on/off.", "Invalid PWM frequency", MessageBoxButton.OK, MessageBoxImage.Warning);

        editor.GetBindingExpression(TextBox.TextProperty)?.UpdateTarget();
    }

    private void OutputDuty_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: OutputConfigItem item } && DataContext is ConfigViewModel vm)
        {
            vm.OutputDutyChangedCommand.Execute(item);
        }
    }

    private void OutputActiveLevel_SourceUpdated(object sender, DataTransferEventArgs e)
    {
        if (sender is FrameworkElement { Tag: OutputConfigItem item } && DataContext is ConfigViewModel vm)
        {
            vm.OutputActiveChangedCommand.Execute(item);
        }
    }

    private void HelpButton_Click(object sender, RoutedEventArgs e)
    {
        var topicId = DataContext switch
        {
            ConfigViewModel { ShowKeypadSettings: true } => "config.keypad",
            ConfigViewModel { SelectedCanModeIndex: 4 or 5 } => "config.io16",
            _ => "config.can"
        };
        new HelpWindow(topicId).Show();
    }
}
