using System.Windows;
using RepairCore.App.ViewModels;

namespace RepairCore.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }
}