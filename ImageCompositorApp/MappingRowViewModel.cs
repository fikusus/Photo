using System.ComponentModel;

namespace ImageCompositorApp;

public class MappingRowViewModel : INotifyPropertyChanged
{
	private string _profilePath = "";

	private string _profileName = "";

	public string KeyLabel { get; set; } = "";

	public string FKey { get; set; } = "";

	public string ProfilePath
	{
		get
		{
			return _profilePath;
		}
		set
		{
			_profilePath = value ?? "";
			OnPropertyChanged("ProfilePath");
		}
	}

	public string ProfileName
	{
		get
		{
			return _profileName;
		}
		set
		{
			_profileName = value ?? "";
			OnPropertyChanged("ProfileName");
		}
	}

	public event PropertyChangedEventHandler? PropertyChanged;

	protected void OnPropertyChanged(string name)
	{
		this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}
}
