using TranslateBasic.Mobile.Services;

namespace TranslateBasic.Mobile;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        MainPage = new MainPage(new TranslationApiClient());
    }
}
