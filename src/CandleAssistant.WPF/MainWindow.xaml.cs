using System.Windows;
using CandleAssistant.Core.Models;
using CandleAssistant.WPF.ViewModels;
using CandleAssistant.WPF.Views;

namespace CandleAssistant.WPF;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainViewModel();
        DataContext = _viewModel;

        _viewModel.RecipeDetailsRequested += OpenRecipeDetails;
    }

    private void OpenRecipeDetails(CandleRecipe recipe)
    {
        var page = new RecipeDetailsPage(recipe);

        page.BackRequested += () =>
        {
            RecipeFrame.Content = null;
            RecipeFrame.Visibility = Visibility.Collapsed;
            MainTabs.Visibility = Visibility.Visible;
            MainTabs.SelectedIndex = 2;
        };

        page.EditRequested += selectedRecipe =>
        {
            _viewModel.EditRecipeFromDetails(selectedRecipe);

            RecipeFrame.Content = null;
            RecipeFrame.Visibility = Visibility.Collapsed;
            MainTabs.Visibility = Visibility.Visible;
            MainTabs.SelectedIndex = 0;
        };

        MainTabs.Visibility = Visibility.Collapsed;
        RecipeFrame.Visibility = Visibility.Visible;
        RecipeFrame.Navigate(page);
    }
}