using CommunityToolkit.Mvvm.Input;
using naget.Assets.Locales;
using System.Text;
using System.Windows.Input;

namespace naget.ViewModels;

public class UpdateCompleteWindowViewModel
{
	public static string WindowTitle => Resources.Updater_Dialog_Complete_Title + " - " + App.ProductName;
	public static string TitleText => Resources.Updater_Dialog_Complete_Title;
	private static CompositeFormat descriptionResource = CompositeFormat.Parse(Resources.Updater_Dialog_Complete_Description);
	public static string DescriptionText => string.Format(null, descriptionResource, App.ProductFullVersion);

	public ICommand CloseCommand { get; }

	public UpdateCompleteWindowViewModel()
	{
		CloseCommand = new RelayCommand(() =>
		{
			App.UpdateCompleteWindow!.Hide();
		});
	}
}
