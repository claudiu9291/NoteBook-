using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Tema_1_MAP
{
    
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            var vm = new MainViewModel();
            vm.RequestHighlight += Vm_RequestHighlight;
            DataContext = vm;
        }
        private System.Windows.Controls.TextBox _activeTextBox;

        private void TextBox_GotFocus(object sender, System.Windows.RoutedEventArgs e)
        {
            _activeTextBox = sender as System.Windows.Controls.TextBox;
        }

        private void Vm_RequestHighlight(int start, int length)
        {
            if (_activeTextBox != null)
            {
                _activeTextBox.Focus();
                _activeTextBox.Select(start, length); 
            }
        }
        
        private void TreeViewItem_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is System.Windows.Controls.TreeViewItem tvi &&
                tvi.DataContext is DirectoryItemViewModel item &&
                item.Type == NodeType.File)
            {
                if (DataContext is MainViewModel vm)
                {
                    vm.OpenTreeFileCommand.Execute(item); 
                    e.Handled = true; 
                }
            }
        }
        
        private System.Windows.Controls.TextBox GetTextBoxFromMenuItem(object sender)
        {
            if (sender is System.Windows.Controls.MenuItem menuItem &&
                menuItem.Parent is System.Windows.Controls.ContextMenu contextMenu &&
                contextMenu.PlacementTarget is System.Windows.Controls.TextBox textBox)
            {
                return textBox;
            }
            return null;
        }

        private void ConvertToUppercase_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            var textBox = GetTextBoxFromMenuItem(sender);
            if (textBox != null && !string.IsNullOrEmpty(textBox.SelectedText))
            {
                textBox.SelectedText = textBox.SelectedText.ToUpper();
            }
        }

        private void ConvertToLowercase_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            var textBox = GetTextBoxFromMenuItem(sender);
            if (textBox != null && !string.IsNullOrEmpty(textBox.SelectedText))
            {
                textBox.SelectedText = textBox.SelectedText.ToLower();
            }
        }

        private void RemoveEmptyLines_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            var textBox = GetTextBoxFromMenuItem(sender);
            if (textBox != null)
            {
                var lines = textBox.Text.Split(new[] { "\r\n", "\r", "\n" }, System.StringSplitOptions.None);
                var nonEmptyLines = System.Linq.Enumerable.Where(lines, l => !string.IsNullOrWhiteSpace(l));
                textBox.Text = string.Join(System.Environment.NewLine, nonEmptyLines);
            }
        }

        private void ToggleReadOnly_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            var textBox = GetTextBoxFromMenuItem(sender);
            if (textBox != null && textBox.DataContext is FileViewModel fileViewModel)
            {
                fileViewModel.IsReadOnly = !fileViewModel.IsReadOnly;
            }
        }
    }
}