using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace ImageCompositorApp;

public partial class SteamDeckMappingWindow : Window
{
	private readonly string _profileFolder;

	private readonly string _mappingFilePath;

	private readonly ObservableCollection<MappingRowViewModel> _rows = new ObservableCollection<MappingRowViewModel>();

	public SteamDeckMappingWindow(string profileFolder, string mappingSaveDirectory)
	{
		InitializeComponent();
		_profileFolder = profileFolder ?? "";
		_mappingFilePath = Path.Combine(string.IsNullOrEmpty(mappingSaveDirectory) ? AppDomain.CurrentDomain.BaseDirectory : mappingSaveDirectory, "steamdeck_mapping.json");
		string[] array = new string[12]
		{
			"F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10",
			"F11", "F12"
		};
		Dictionary<string, string> dictionary = LoadMappingFromFile();
		for (int i = 0; i < 12; i++)
		{
			string text = array[i];
			string value;
			string text2 = (dictionary.TryGetValue(text, out value) ? (value ?? "") : "");
			_rows.Add(new MappingRowViewModel
			{
				KeyLabel = "Ctrl + " + text,
				FKey = text,
				ProfilePath = text2,
				ProfileName = (string.IsNullOrEmpty(text2) ? "" : Path.GetFileName(text2))
			});
		}
		MappingItemsControl.ItemsSource = _rows;
	}

	private Dictionary<string, string> LoadMappingFromFile()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		if (string.IsNullOrEmpty(_mappingFilePath) || !File.Exists(_mappingFilePath))
		{
			return dictionary;
		}
		try
		{
			string json = File.ReadAllText(_mappingFilePath);
			Dictionary<string, string> dictionary2 = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
			if (dictionary2 != null)
			{
				foreach (KeyValuePair<string, string> item in dictionary2)
				{
					dictionary[item.Key] = item.Value ?? "";
				}
			}
		}
		catch
		{
		}
		return dictionary;
	}

	private void AddMapping_Click(object sender, RoutedEventArgs e)
	{
		if (sender is Button { DataContext: MappingRowViewModel dataContext })
		{
			string initialDirectory = (Directory.Exists(_profileFolder) ? _profileFolder : Environment.GetFolderPath(Environment.SpecialFolder.Personal));
			OpenFileDialog openFileDialog = new OpenFileDialog
			{
				Title = "Select profile (JSON)",
				Filter = "Profile files (*.json)|*.json|All files (*.*)|*.*",
				InitialDirectory = initialDirectory
			};
			if (openFileDialog.ShowDialog() == true)
			{
				dataContext.ProfilePath = openFileDialog.FileName;
				dataContext.ProfileName = Path.GetFileName(openFileDialog.FileName);
			}
		}
	}

	private void DeleteMapping_Click(object sender, RoutedEventArgs e)
	{
		if (sender is Button { DataContext: MappingRowViewModel dataContext })
		{
			MessageBoxResult messageBoxResult = MessageBox.Show("Do you want to remove this steam deck key event?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question);
			if (messageBoxResult == MessageBoxResult.Yes)
			{
				dataContext.ProfilePath = "";
				dataContext.ProfileName = "";
			}
		}
	}

	private void UpdateSetting_Click(object sender, RoutedEventArgs e)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		foreach (MappingRowViewModel row in _rows)
		{
			dictionary[row.FKey] = row.ProfilePath ?? "";
		}
		try
		{
			string directoryName = Path.GetDirectoryName(_mappingFilePath);
			if (!string.IsNullOrEmpty(directoryName) && !Directory.Exists(directoryName))
			{
				Directory.CreateDirectory(directoryName);
			}
			string contents = JsonSerializer.Serialize(dictionary, new JsonSerializerOptions
			{
				WriteIndented = true
			});
			File.WriteAllText(_mappingFilePath, contents);
			MessageBox.Show("Steam Deck mapping saved.", "Saved", MessageBoxButton.OK, MessageBoxImage.Asterisk);
			base.DialogResult = true;
		}
		catch (Exception ex)
		{
			MessageBox.Show("Failed to save: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
		}
		Close();
	}
}
