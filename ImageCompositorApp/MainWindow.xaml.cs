using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace ImageCompositorApp;

public partial class MainWindow : Window
{
	private static class NativeMethods
	{
		[DllImport("gdi32.dll")]
		[return: MarshalAs(UnmanagedType.Bool)]
		internal static extern bool DeleteObject(nint hObject);
	}

	private FileSystemWatcher? _fileWatcher;

	private FileSystemWatcher? _outputFileWatcher;

	private ImageCompositorService? _compositorService;

	private readonly HashSet<string> _processedFiles = new HashSet<string>();

	private readonly HashSet<string> _printedFiles = new HashSet<string>();

	private readonly HashSet<string> _displayedPreviewImages = new HashSet<string>();

	private string? _currentInputImagePath;

	private bool _updatingControls = false;

	private bool _isInitialized = false;

	private DispatcherTimer? _previewUpdateTimer;

	private DispatcherTimer? _firstImageSizeApplyTimer;

	private DispatcherTimer? _secondImageSizeApplyTimer;

	private DispatcherTimer? _thirdImageSizeApplyTimer;

	private Bitmap? _customMask;

	private double _zoomLevel = 1.0;

	private bool _updatingZoomFromTextBox = false;

	private List<string> _inputFolderImages = new List<string>();

	private int _currentImageIndex = -1;

	private int _fixedImageWidth = 0;

	private int _fixedImageHeight = 0;

	private int _previousImageWidth = 0;

	private int _previousImageHeight = 0;

	private float _previousImageScale = 100f;

	private bool _isGrayscaleEnabled = false;

	private List<string> _templateFiles = new List<string>();

	private int _currentTemplateIndex = -1;

	private string _templateFolder = "";

	private FileSystemWatcher? _templateFolderWatcher = null;

	private string _currentProfilePath = "";

	private string _selectedLayout = "";

	private string _autoPrintLayout = "";

	private List<string> _profileFiles = new List<string>();

	private Dictionary<string, string> _steamDeckMappings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private System.Windows.Controls.Button? _activeLayoutButton = null;

	private System.Windows.Controls.Button? _activeImageCountButton = null;

	private string? _currentSecondImagePath = null;

	private string? _currentThirdImagePath = null;

	private int _fixedSecondImageWidth = 0;

	private int _fixedSecondImageHeight = 0;

	private int _previousSecondImageWidth = 0;

	private int _previousSecondImageHeight = 0;

	private float _previousSecondImageScale = 100f;

	private int _fixedThirdImageWidth = 0;

	private int _fixedThirdImageHeight = 0;

	private int _previousThirdImageWidth = 0;

	private int _previousThirdImageHeight = 0;

	private float _previousThirdImageScale = 100f;

	private bool _isSecondImageGrayscaleEnabled = false;

	private bool _isThirdImageGrayscaleEnabled = false;

	private int _imageCountMode = 1;

	private int _lastProcessedImageIndex = -1;

	private int _originalImageWidth = 0;

	private int _originalImageHeight = 0;

	private int _originalSecondImageWidth = 0;

	private int _originalSecondImageHeight = 0;

	private int _originalThirdImageWidth = 0;

	private int _originalThirdImageHeight = 0;

	private string _lastClickedArrowButton = "";

	private string _lastClickedSlider = "";

	private string _configFilePath = "";

	private string _latestSettingsFilePath = "";

	private bool _useInternalPrintFormat = true;

	public MainWindow()
	{
		//IL_0230: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_024f: Expected O, but got Unknown
		//IL_0268: Unknown result type (might be due to invalid IL or missing references)
		//IL_026d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0287: Expected O, but got Unknown
		//IL_02a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bf: Expected O, but got Unknown
		//IL_02d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f7: Expected O, but got Unknown
		InitializeComponent();
		AutoLoadLayoutImages();
		string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
		_configFilePath = Path.Combine(baseDirectory, "app_config.json");
		_latestSettingsFilePath = Path.Combine(baseDirectory, "latest.json");
		LoadSteamDeckMappings();
		if (!LoadLatestSettings())
		{
			LoadSavedOutputFolder();
			LoadSavedInputFolder();
		}
		_previewUpdateTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(300.0)
		};
		_previewUpdateTimer.Tick += delegate
		{
			_previewUpdateTimer.Stop();
			UpdatePreview();
		};
		_firstImageSizeApplyTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(350.0)
		};
		_firstImageSizeApplyTimer.Tick += delegate
		{
			_firstImageSizeApplyTimer.Stop();
			ApplyFirstImageSizeFromTextBoxes();
		};
		_secondImageSizeApplyTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(350.0)
		};
		_secondImageSizeApplyTimer.Tick += delegate
		{
			_secondImageSizeApplyTimer.Stop();
			ApplySecondImageSizeFromTextBoxes();
		};
		_thirdImageSizeApplyTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(350.0)
		};
		_thirdImageSizeApplyTimer.Tick += delegate
		{
			_thirdImageSizeApplyTimer.Stop();
			ApplyThirdImageSizeFromTextBoxes();
		};
		ImageWidthTextBox.TextChanged += delegate
		{
			if (!_updatingControls)
			{
				DispatcherTimer? firstImageSizeApplyTimer = _firstImageSizeApplyTimer;
				if (firstImageSizeApplyTimer != null)
				{
					firstImageSizeApplyTimer.Stop();
				}
				DispatcherTimer? firstImageSizeApplyTimer2 = _firstImageSizeApplyTimer;
				if (firstImageSizeApplyTimer2 != null)
				{
					firstImageSizeApplyTimer2.Start();
				}
			}
		};
		ImageHeightTextBox.TextChanged += delegate
		{
			if (!_updatingControls)
			{
				DispatcherTimer? firstImageSizeApplyTimer = _firstImageSizeApplyTimer;
				if (firstImageSizeApplyTimer != null)
				{
					firstImageSizeApplyTimer.Stop();
				}
				DispatcherTimer? firstImageSizeApplyTimer2 = _firstImageSizeApplyTimer;
				if (firstImageSizeApplyTimer2 != null)
				{
					firstImageSizeApplyTimer2.Start();
				}
			}
		};
		SecondImageWidthTextBox.TextChanged += delegate
		{
			if (!_updatingControls)
			{
				DispatcherTimer? secondImageSizeApplyTimer = _secondImageSizeApplyTimer;
				if (secondImageSizeApplyTimer != null)
				{
					secondImageSizeApplyTimer.Stop();
				}
				DispatcherTimer? secondImageSizeApplyTimer2 = _secondImageSizeApplyTimer;
				if (secondImageSizeApplyTimer2 != null)
				{
					secondImageSizeApplyTimer2.Start();
				}
			}
		};
		SecondImageHeightTextBox.TextChanged += delegate
		{
			if (!_updatingControls)
			{
				DispatcherTimer? secondImageSizeApplyTimer = _secondImageSizeApplyTimer;
				if (secondImageSizeApplyTimer != null)
				{
					secondImageSizeApplyTimer.Stop();
				}
				DispatcherTimer? secondImageSizeApplyTimer2 = _secondImageSizeApplyTimer;
				if (secondImageSizeApplyTimer2 != null)
				{
					secondImageSizeApplyTimer2.Start();
				}
			}
		};
		ThirdImageWidthTextBox.TextChanged += delegate
		{
			if (!_updatingControls)
			{
				DispatcherTimer? thirdImageSizeApplyTimer = _thirdImageSizeApplyTimer;
				if (thirdImageSizeApplyTimer != null)
				{
					thirdImageSizeApplyTimer.Stop();
				}
				DispatcherTimer? thirdImageSizeApplyTimer2 = _thirdImageSizeApplyTimer;
				if (thirdImageSizeApplyTimer2 != null)
				{
					thirdImageSizeApplyTimer2.Start();
				}
			}
		};
		ThirdImageHeightTextBox.TextChanged += delegate
		{
			if (!_updatingControls)
			{
				DispatcherTimer? thirdImageSizeApplyTimer = _thirdImageSizeApplyTimer;
				if (thirdImageSizeApplyTimer != null)
				{
					thirdImageSizeApplyTimer.Stop();
				}
				DispatcherTimer? thirdImageSizeApplyTimer2 = _thirdImageSizeApplyTimer;
				if (thirdImageSizeApplyTimer2 != null)
				{
					thirdImageSizeApplyTimer2.Start();
				}
			}
		};
		_isInitialized = true;
		if (SingleImageButton != null)
		{
			_activeImageCountButton = SingleImageButton;
			SingleImageButton.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(173, 216, 230));
		}
		base.KeyDown += MainWindow_KeyDown;
		base.PreviewKeyDown += MainWindow_PreviewKeyDown;
		SetupSliderMouseWheelHandlers();
		SetupTextBoxKeyboardHandlers();
		UpdateImageSectionVisibility();
		base.StateChanged += MainWindow_StateChanged;
		LogMessage("Auto Image Print test version started. Load a frame image to begin.");
	}

	private void MainWindow_StateChanged(object? sender, EventArgs e)
	{
	}

	private void AutoLoadLayoutImages()
	{
		string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
		string[] array = new string[10] { "Frame.png", "Frame.jpg", "frame.png", "frame.jpg", "Layout.png", "Layout.jpg", "layout.png", "layout.jpg", "PhotoFrame.png", "PhotoFrame.jpg" };
		string[] array2 = array;
		foreach (string text in array2)
		{
			string text2 = Path.Combine(baseDirectory, text);
			if (File.Exists(text2))
			{
				Layout1PathTextBox.Text = text2;
				LoadPreviewImage(OutputPreview, text2);
				LogMessage("Auto-loaded Frame Image: " + text);
				break;
			}
		}
	}

	private void BrowseLayout1_Click(object sender, RoutedEventArgs e)
	{
		string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
		_templateFolder = Path.Combine(baseDirectory, "template");
		if (!Directory.Exists(_templateFolder))
		{
			Directory.CreateDirectory(_templateFolder);
		}
		EnsureTemplateFolderWatcher();
		Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog
		{
			Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files (*.*)|*.*",
			Title = "Select Template Frame Image",
			InitialDirectory = _templateFolder,
			CheckFileExists = true
		};
		if (openFileDialog.ShowDialog() != true)
		{
			return;
		}
		string text = openFileDialog.FileName;
		if (!text.StartsWith(_templateFolder, StringComparison.OrdinalIgnoreCase))
		{
			try
			{
				using Bitmap bitmap = new Bitmap(text);
				float horizontalResolution = bitmap.HorizontalResolution;
				float verticalResolution = bitmap.VerticalResolution;
				bool flag = horizontalResolution <= 0f || verticalResolution <= 0f || horizontalResolution > 96.5f || verticalResolution > 96.5f || Math.Abs(horizontalResolution - 96f) > 0.5f || Math.Abs(verticalResolution - 96f) > 0.5f;
				string fileName = Path.GetFileName(text);
				string text2 = Path.Combine(_templateFolder, fileName);
				int num = 1;
				while (File.Exists(text2))
				{
					string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
					string extension = Path.GetExtension(fileName);
					text2 = Path.Combine(_templateFolder, $"{fileNameWithoutExtension}_{num}{extension}");
					num++;
				}
				if (flag)
				{
					string text3 = Path.GetExtension(text2).ToLower();
					using (Bitmap bitmap2 = new Bitmap(bitmap.Width, bitmap.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
					{
						bitmap2.SetResolution(96f, 96f);
						using (Graphics graphics = Graphics.FromImage(bitmap2))
						{
							graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
							graphics.SmoothingMode = SmoothingMode.HighQuality;
							graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
							graphics.CompositingQuality = CompositingQuality.HighQuality;
							graphics.DrawImage(bitmap, 0, 0, bitmap.Width, bitmap.Height);
						}
						ImageFormat imageFormat;
						switch (text3)
						{
						default:
							imageFormat = ImageFormat.Png;
							break;
						case ".gif":
							imageFormat = ImageFormat.Gif;
							break;
						case ".bmp":
							imageFormat = ImageFormat.Bmp;
							break;
						case ".jpg":
						case ".jpeg":
							imageFormat = ImageFormat.Jpeg;
							break;
						case ".png":
							imageFormat = ImageFormat.Png;
							break;
						}
						ImageFormat format = imageFormat;
						bitmap2.Save(text2, format);
					}
					LogMessage($"Copied and normalized template to 96 DPI: {Path.GetFileName(text2)} (was {horizontalResolution}x{verticalResolution} DPI)");
				}
				else
				{
					File.Copy(text, text2, overwrite: false);
					LogMessage("Copied template into template folder: " + Path.GetFileName(text2));
				}
				text = text2;
			}
			catch (Exception ex)
			{
				System.Windows.MessageBox.Show("Failed to import template into template folder: " + ex.Message, "Template Error", MessageBoxButton.OK, MessageBoxImage.Hand);
				return;
			}
		}
		ConvertTemplateTo96DpiIfNeeded(text);
		Layout1PathTextBox.Text = text;
		LoadPreviewImage(OutputPreview, text);
		_zoomLevel = (_useInternalPrintFormat ? 0.58 : 0.4);
		UpdateZoom();
		LogMessage("Template Frame loaded: " + Path.GetFileName(text));
		if (_templateFiles.Contains(text))
		{
			_currentTemplateIndex = _templateFiles.IndexOf(text);
		}
		else
		{
			LoadTemplates(autoLoadFirst: false);
			if (_templateFiles.Contains(text))
			{
				_currentTemplateIndex = _templateFiles.IndexOf(text);
				Layout1PathTextBox.Text = text;
				LoadPreviewImage(OutputPreview, text);
				_zoomLevel = (_useInternalPrintFormat ? 0.58 : 0.4);
				UpdateZoom();
			}
		}
		if (!string.IsNullOrEmpty(_currentInputImagePath) && File.Exists(_currentInputImagePath))
		{
			UpdatePreview();
		}
	}

	private bool ConvertTemplateTo96DpiIfNeeded(string imagePath)
	{
		if (string.IsNullOrEmpty(imagePath) || !File.Exists(imagePath))
		{
			return false;
		}
		string text = Path.GetExtension(imagePath).ToLower();
		if (text != ".png" && text != ".jpg" && text != ".jpeg" && text != ".bmp" && text != ".gif")
		{
			return false;
		}
		try
		{
			using Bitmap bitmap = new Bitmap(imagePath);
			float horizontalResolution = bitmap.HorizontalResolution;
			float verticalResolution = bitmap.VerticalResolution;
			if (!(horizontalResolution <= 0f) && !(verticalResolution <= 0f) && !(horizontalResolution > 96.5f) && !(verticalResolution > 96.5f) && !(Math.Abs(horizontalResolution - 96f) > 0.5f) && !(Math.Abs(verticalResolution - 96f) > 0.5f))
			{
				return false;
			}
			using (Bitmap bitmap2 = new Bitmap(bitmap.Width, bitmap.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
			{
				bitmap2.SetResolution(96f, 96f);
				using (Graphics graphics = Graphics.FromImage(bitmap2))
				{
					graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
					graphics.SmoothingMode = SmoothingMode.HighQuality;
					graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
					graphics.CompositingQuality = CompositingQuality.HighQuality;
					graphics.DrawImage(bitmap, 0, 0, bitmap.Width, bitmap.Height);
				}
				ImageFormat imageFormat;
				switch (text)
				{
				default:
					imageFormat = ImageFormat.Png;
					break;
				case ".gif":
					imageFormat = ImageFormat.Gif;
					break;
				case ".bmp":
					imageFormat = ImageFormat.Bmp;
					break;
				case ".jpg":
				case ".jpeg":
					imageFormat = ImageFormat.Jpeg;
					break;
				case ".png":
					imageFormat = ImageFormat.Png;
					break;
				}
				ImageFormat format = imageFormat;
				bitmap2.Save(imagePath, format);
			}
			LogMessage($"Template converted to 96 DPI: {Path.GetFileName(imagePath)} (was {horizontalResolution}x{verticalResolution} DPI)");
			return true;
		}
		catch (Exception ex)
		{
			LogMessage("Failed to convert template to 96 DPI (" + Path.GetFileName(imagePath) + "): " + ex.Message);
			return false;
		}
	}

	private void EnsureTemplateFolderWatcher()
	{
		if (string.IsNullOrEmpty(_templateFolder) || !Directory.Exists(_templateFolder) || _templateFolderWatcher != null)
		{
			return;
		}
		try
		{
			_templateFolderWatcher = new FileSystemWatcher(_templateFolder)
			{
				NotifyFilter = (NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime),
				Filter = "*.*"
			};
			_templateFolderWatcher.Created += TemplateFolderWatcher_OnChange;
			_templateFolderWatcher.Changed += TemplateFolderWatcher_OnChange;
			_templateFolderWatcher.EnableRaisingEvents = true;
			LogMessage("Template folder watcher started: high-DPI images will be auto-converted to 96 DPI.");
		}
		catch (Exception ex)
		{
			LogMessage("Template folder watcher could not start: " + ex.Message);
		}
	}

	private void TemplateFolderWatcher_OnChange(object sender, FileSystemEventArgs e)
	{
		string path = e.FullPath;
		string text = Path.GetExtension(path).ToLower();
		if (text != ".png" && text != ".jpg" && text != ".jpeg" && text != ".bmp" && text != ".gif")
		{
			return;
		}
		((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)delegate
		{
			try
			{
				Thread.Sleep(400);
				if (File.Exists(path))
				{
					ConvertTemplateTo96DpiIfNeeded(path);
				}
			}
			catch
			{
			}
		}, (DispatcherPriority)4, Array.Empty<object>());
	}

	private void LoadTemplates(bool autoLoadFirst = true)
	{
		_templateFiles.Clear();
		_currentTemplateIndex = -1;
		if (string.IsNullOrEmpty(_templateFolder) || !Directory.Exists(_templateFolder))
		{
			return;
		}
		string[] collection = (from f in Directory.GetFiles(_templateFolder, "*.*", SearchOption.TopDirectoryOnly).Where(delegate(string f)
			{
				string text = Path.GetExtension(f).ToLower();
				int result;
				switch (text)
				{
				default:
					result = ((text == ".gif") ? 1 : 0);
					break;
				case ".png":
				case ".jpg":
				case ".jpeg":
				case ".bmp":
					result = 1;
					break;
				}
				return (byte)result != 0;
			})
			orderby f
			select f).ToArray();
		_templateFiles.AddRange(collection);
		if (_templateFiles.Count > 0 && autoLoadFirst)
		{
			_currentTemplateIndex = 0;
			LoadTemplate(_currentTemplateIndex);
		}
	}

	private void LoadTemplate(int index)
	{
		if (index >= 0 && index < _templateFiles.Count)
		{
			string text = _templateFiles[index];
			Layout1PathTextBox.Text = text;
			LoadPreviewImage(OutputPreview, text);
			_zoomLevel = (_useInternalPrintFormat ? 0.58 : 0.4);
			UpdateZoom();
			LogMessage("Template loaded: " + Path.GetFileName(text));
			if (!string.IsNullOrEmpty(_currentInputImagePath) && File.Exists(_currentInputImagePath))
			{
				UpdatePreview();
			}
		}
	}

	private void BrowseInputFolder_Click(object sender, RoutedEventArgs e)
	{
		using FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();
		folderBrowserDialog.Description = "Select Input Folder";
		string savedInputFolder = GetSavedInputFolder();
		if (!string.IsNullOrEmpty(savedInputFolder) && Directory.Exists(savedInputFolder))
		{
			folderBrowserDialog.SelectedPath = savedInputFolder;
		}
		if (folderBrowserDialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
		{
			return;
		}
		string selectedPath = folderBrowserDialog.SelectedPath;
		SaveInputFolder(selectedPath);
		string text = DateTime.Now.ToString("dd-MM-yyyy");
		string text2 = Path.Combine(selectedPath, text);
		bool flag = false;
		if (!Directory.Exists(text2))
		{
			Directory.CreateDirectory(text2);
			flag = true;
			LogMessage("Created date folder: " + text2);
		}
		InputFolderTextBox.Text = text2;
		LogMessage("Input folder set: " + text2);
		if (flag)
		{
			System.Windows.MessageBox.Show(text + " folder generated successfully.", "Folder Created", MessageBoxButton.OK, MessageBoxImage.Asterisk);
		}
		SetupInputFolderWatcher(text2);
		LoadInputFolderImages();
		ApplyInitialPositioningForMode();
		if (_inputFolderImages.Count > 0 && !string.IsNullOrEmpty(Layout1PathTextBox.Text) && File.Exists(Layout1PathTextBox.Text))
		{
			_currentImageIndex = 0;
			if (_imageCountMode == 1)
			{
				_updatingControls = true;
				PositionXSlider.Value = 0.0;
				PositionYSlider.Value = 0.0;
				ScaleSlider.Value = 50.0;
				PositionXTextBox.Text = "0";
				PositionYTextBox.Text = "0";
				ScaleTextBox.Text = "50";
				_previousImageScale = 50f;
				_updatingControls = false;
				LoadAndDisplayImage(_inputFolderImages[0]);
				UpdatePreview();
			}
			else
			{
				LoadAndDisplayMultipleImages();
			}
		}
	}

	private void LoadInputFolderImages()
	{
		string text = null;
		if (_currentImageIndex >= 0 && _currentImageIndex < _inputFolderImages.Count)
		{
			text = _inputFolderImages[_currentImageIndex];
		}
		_inputFolderImages.Clear();
		if (string.IsNullOrWhiteSpace(InputFolderTextBox.Text) || !Directory.Exists(InputFolderTextBox.Text))
		{
			_currentImageIndex = -1;
			UpdateNavigationButtons();
			return;
		}
		string[] collection = (from f in Directory.GetFiles(InputFolderTextBox.Text, "*.*", SearchOption.TopDirectoryOnly).Where(delegate(string f)
			{
				string text2 = Path.GetExtension(f).ToLower();
				int result;
				switch (text2)
				{
				default:
					result = ((text2 == ".gif") ? 1 : 0);
					break;
				case ".jpg":
				case ".jpeg":
				case ".png":
				case ".bmp":
					result = 1;
					break;
				}
				return (byte)result != 0;
			})
			orderby f
			select f).ToArray();
		_inputFolderImages.AddRange(collection);
		if (text != null)
		{
			int num = _inputFolderImages.IndexOf(text);
			if (num >= 0)
			{
				_currentImageIndex = num;
			}
			else
			{
				_currentImageIndex = -1;
			}
		}
		else
		{
			_currentImageIndex = -1;
		}
		UpdateNavigationButtons();
	}

	private void LoadAndDisplayImage(string imagePath)
	{
		if (File.Exists(imagePath))
		{
			_currentInputImagePath = imagePath;
			LoadImageDimensions(imagePath, ref _originalImageWidth, ref _originalImageHeight);
			if (_fixedImageWidth > 0 && _fixedImageHeight > 0)
			{
				_previousImageWidth = _fixedImageWidth;
				_previousImageHeight = _fixedImageHeight;
			}
			else
			{
				_previousImageWidth = _originalImageWidth;
				_previousImageHeight = _originalImageHeight;
			}
			_previousImageScale = (float)ScaleSlider.Value;
			UpdateImageDimensionsDisplay();
			UpdateNavigationButtons();
			if (!string.IsNullOrEmpty(Layout1PathTextBox.Text) && File.Exists(Layout1PathTextBox.Text))
			{
				UpdatePreview();
			}
		}
	}

	private void LoadImageDimensions(string imagePath, ref int width, ref int height)
	{
		try
		{
			if (File.Exists(imagePath))
			{
				using (System.Drawing.Image image = System.Drawing.Image.FromFile(imagePath))
				{
					width = image.Width;
					height = image.Height;
					return;
				}
			}
		}
		catch
		{
			width = 0;
			height = 0;
		}
	}

	private (int effectiveFixedWidth, int effectiveFixedHeight, float effectiveScale) CalculateEffectiveSize(int fixedWidth, int fixedHeight, float scale)
	{
		if (fixedWidth > 0 && fixedHeight > 0)
		{
			int item = (int)((float)fixedWidth * (scale / 100f));
			int item2 = (int)((float)fixedHeight * (scale / 100f));
			return (effectiveFixedWidth: item, effectiveFixedHeight: item2, effectiveScale: 100f);
		}
		return (effectiveFixedWidth: 0, effectiveFixedHeight: 0, effectiveScale: scale);
	}

	private void UpdateImageDimensionsDisplay()
	{
		if (_updatingControls)
		{
			return;
		}
		_updatingControls = true;
		if (_fixedImageWidth > 0 && _fixedImageHeight > 0)
		{
			float num = (float)ScaleSlider.Value / 100f;
			int num2 = (int)((float)_fixedImageWidth * num);
			int num3 = (int)((float)_fixedImageHeight * num);
			ImageWidthTextBox.Text = num2.ToString();
			ImageHeightTextBox.Text = num3.ToString();
		}
		else if (_originalImageWidth > 0 && _originalImageHeight > 0)
		{
			float num4 = (float)ScaleSlider.Value / 100f;
			int num5 = (int)((float)_originalImageWidth * num4);
			int num6 = (int)((float)_originalImageHeight * num4);
			ImageWidthTextBox.Text = num5.ToString();
			ImageHeightTextBox.Text = num6.ToString();
		}
		else
		{
			ImageWidthTextBox.Text = "0";
			ImageHeightTextBox.Text = "0";
		}
		if (_imageCountMode >= 2)
		{
			if (_fixedSecondImageWidth > 0 && _fixedSecondImageHeight > 0)
			{
				float num7 = (float)SecondImageScaleSlider.Value / 100f;
				int num8 = (int)((float)_fixedSecondImageWidth * num7);
				int num9 = (int)((float)_fixedSecondImageHeight * num7);
				SecondImageWidthTextBox.Text = num8.ToString();
				SecondImageHeightTextBox.Text = num9.ToString();
			}
			else if (_originalSecondImageWidth > 0 && _originalSecondImageHeight > 0)
			{
				float num10 = (float)SecondImageScaleSlider.Value / 100f;
				int num11 = (int)((float)_originalSecondImageWidth * num10);
				int num12 = (int)((float)_originalSecondImageHeight * num10);
				SecondImageWidthTextBox.Text = num11.ToString();
				SecondImageHeightTextBox.Text = num12.ToString();
			}
			else
			{
				SecondImageWidthTextBox.Text = "0";
				SecondImageHeightTextBox.Text = "0";
			}
		}
		if (_imageCountMode == 3)
		{
			if (_fixedThirdImageWidth > 0 && _fixedThirdImageHeight > 0)
			{
				float num13 = (float)ThirdImageScaleSlider.Value / 100f;
				int num14 = (int)((float)_fixedThirdImageWidth * num13);
				int num15 = (int)((float)_fixedThirdImageHeight * num13);
				ThirdImageWidthTextBox.Text = num14.ToString();
				ThirdImageHeightTextBox.Text = num15.ToString();
			}
			else if (_originalThirdImageWidth > 0 && _originalThirdImageHeight > 0)
			{
				float num16 = (float)ThirdImageScaleSlider.Value / 100f;
				int num17 = (int)((float)_originalThirdImageWidth * num16);
				int num18 = (int)((float)_originalThirdImageHeight * num16);
				ThirdImageWidthTextBox.Text = num17.ToString();
				ThirdImageHeightTextBox.Text = num18.ToString();
			}
			else
			{
				ThirdImageWidthTextBox.Text = "0";
				ThirdImageHeightTextBox.Text = "0";
			}
		}
		_updatingControls = false;
	}

	private void BrowseOutputFolder_Click(object sender, RoutedEventArgs e)
	{
		using FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();
		folderBrowserDialog.Description = "Select Output Folder";
		string savedOutputFolder = GetSavedOutputFolder();
		if (!string.IsNullOrEmpty(savedOutputFolder) && Directory.Exists(savedOutputFolder))
		{
			folderBrowserDialog.SelectedPath = savedOutputFolder;
		}
		if (folderBrowserDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
		{
			OutputFolderTextBox.Text = folderBrowserDialog.SelectedPath;
			LogMessage("Output folder set: " + folderBrowserDialog.SelectedPath);
			SaveOutputFolder(folderBrowserDialog.SelectedPath);
			if (_outputFileWatcher != null)
			{
				_outputFileWatcher.EnableRaisingEvents = false;
				_outputFileWatcher.Path = folderBrowserDialog.SelectedPath;
				_outputFileWatcher.EnableRaisingEvents = true;
			}
		}
	}

	private void SaveFolders(string? inputFolder = null, string? outputFolder = null)
	{
		try
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>();
			if (File.Exists(_configFilePath))
			{
				string json = File.ReadAllText(_configFilePath);
				using JsonDocument jsonDocument = JsonDocument.Parse(json);
				foreach (JsonProperty item in jsonDocument.RootElement.EnumerateObject())
				{
					dictionary[item.Name] = item.Value.GetString() ?? "";
				}
			}
			if (inputFolder != null)
			{
				dictionary["LastInputFolder"] = inputFolder;
			}
			if (outputFolder != null)
			{
				dictionary["LastOutputFolder"] = outputFolder;
			}
			string contents = JsonSerializer.Serialize(dictionary, new JsonSerializerOptions
			{
				WriteIndented = true
			});
			File.WriteAllText(_configFilePath, contents);
		}
		catch (Exception ex)
		{
			LogMessage("Error saving folders: " + ex.Message);
		}
	}

	private void SaveOutputFolder(string folderPath)
	{
		SaveFolders(null, folderPath);
	}

	private void SaveInputFolder(string folderPath)
	{
		SaveFolders(folderPath);
	}

	private string GetSavedOutputFolder()
	{
		try
		{
			if (File.Exists(_configFilePath))
			{
				string json = File.ReadAllText(_configFilePath);
				using JsonDocument jsonDocument = JsonDocument.Parse(json);
				if (jsonDocument.RootElement.TryGetProperty("LastOutputFolder", out var value))
				{
					string text = value.GetString() ?? "";
					if (!string.IsNullOrEmpty(text) && Directory.Exists(text))
					{
						return text;
					}
				}
			}
		}
		catch (Exception ex)
		{
			LogMessage("Error loading saved output folder: " + ex.Message);
		}
		return "";
	}

	private string GetSavedInputFolder()
	{
		try
		{
			if (File.Exists(_configFilePath))
			{
				string json = File.ReadAllText(_configFilePath);
				using JsonDocument jsonDocument = JsonDocument.Parse(json);
				if (jsonDocument.RootElement.TryGetProperty("LastInputFolder", out var value))
				{
					string text = value.GetString() ?? "";
					if (!string.IsNullOrEmpty(text) && Directory.Exists(text))
					{
						return text;
					}
				}
			}
		}
		catch (Exception ex)
		{
			LogMessage("Error loading saved input folder: " + ex.Message);
		}
		return "";
	}

	private void LoadSavedOutputFolder()
	{
		string savedOutputFolder = GetSavedOutputFolder();
		if (!string.IsNullOrEmpty(savedOutputFolder))
		{
			OutputFolderTextBox.Text = savedOutputFolder;
			LogMessage("Loaded saved output folder: " + savedOutputFolder);
		}
	}

	private void LoadSavedInputFolder()
	{
		string savedInputFolder = GetSavedInputFolder();
		if (string.IsNullOrEmpty(savedInputFolder))
		{
			return;
		}
		string path = DateTime.Now.ToString("dd-MM-yyyy");
		string text = Path.Combine(savedInputFolder, path);
		if (!Directory.Exists(text))
		{
			Directory.CreateDirectory(text);
			LogMessage("Created date folder: " + text);
		}
		InputFolderTextBox.Text = text;
		LogMessage("Loaded saved input folder: " + text);
		SetupInputFolderWatcher(text);
		LoadInputFolderImages();
		ApplyInitialPositioningForMode();
		if (_inputFolderImages.Count > 0 && !string.IsNullOrEmpty(Layout1PathTextBox.Text) && File.Exists(Layout1PathTextBox.Text))
		{
			_currentImageIndex = 0;
			if (_imageCountMode == 1)
			{
				_updatingControls = true;
				PositionXSlider.Value = 0.0;
				PositionYSlider.Value = 0.0;
				ScaleSlider.Value = 50.0;
				PositionXTextBox.Text = "0";
				PositionYTextBox.Text = "0";
				ScaleTextBox.Text = "50";
				_previousImageScale = 50f;
				_updatingControls = false;
				LoadAndDisplayImage(_inputFolderImages[0]);
				UpdatePreview();
			}
			else
			{
				LoadAndDisplayMultipleImages();
			}
		}
	}

	private void SaveLatestSettings()
	{
		try
		{
			string text = InputFolderTextBox?.Text ?? "";
			if (!string.IsNullOrEmpty(text))
			{
				string fileName = Path.GetFileName(text);
				if (Regex.IsMatch(fileName, "^\\d{2}-\\d{2}-\\d{4}$"))
				{
					string text2 = Path.GetDirectoryName(text) ?? "";
					if (!string.IsNullOrEmpty(text2) && Directory.Exists(text2))
					{
						SaveInputFolder(text2);
					}
				}
				else
				{
					SaveInputFolder(text);
				}
			}
			string text3 = OutputFolderTextBox?.Text ?? "";
			if (!string.IsNullOrEmpty(text3))
			{
				SaveOutputFolder(text3);
			}
			ProfileData value = new ProfileData
			{
				TemplateFilePath = (Layout1PathTextBox?.Text ?? ""),
				InputFolder = text,
				OutputFolder = text3,
				Width = _fixedImageWidth,
				Height = _fixedImageHeight,
				IsGrayscaleEnabled = _isGrayscaleEnabled,
				PositionX = ((PositionXSlider != null) ? ((int)PositionXSlider.Value) : 0),
				PositionY = ((PositionYSlider != null) ? ((int)PositionYSlider.Value) : 0),
				Scale = ((ScaleSlider != null) ? ((float)ScaleSlider.Value) : 100f),
				ImageCountMode = _imageCountMode,
				SelectedLayout = _selectedLayout,
				PreviewZoomPercent = _zoomLevel * 100.0,
				SecondImageWidth = _fixedSecondImageWidth,
				SecondImageHeight = _fixedSecondImageHeight,
				IsSecondImageGrayscaleEnabled = _isSecondImageGrayscaleEnabled,
				SecondImagePositionX = ((SecondImagePositionXSlider != null) ? ((int)SecondImagePositionXSlider.Value) : 0),
				SecondImagePositionY = ((SecondImagePositionYSlider != null) ? ((int)SecondImagePositionYSlider.Value) : 0),
				SecondImageScale = ((SecondImageScaleSlider != null) ? ((float)SecondImageScaleSlider.Value) : 100f),
				ThirdImageWidth = _fixedThirdImageWidth,
				ThirdImageHeight = _fixedThirdImageHeight,
				IsThirdImageGrayscaleEnabled = _isThirdImageGrayscaleEnabled,
				ThirdImagePositionX = ((ThirdImagePositionXSlider != null) ? ((int)ThirdImagePositionXSlider.Value) : 0),
				ThirdImagePositionY = ((ThirdImagePositionYSlider != null) ? ((int)ThirdImagePositionYSlider.Value) : 0),
				ThirdImageScale = ((ThirdImageScaleSlider != null) ? ((float)ThirdImageScaleSlider.Value) : 100f)
			};
			JsonSerializerOptions options = new JsonSerializerOptions
			{
				WriteIndented = true
			};
			string contents = JsonSerializer.Serialize(value, options);
			File.WriteAllText(_latestSettingsFilePath, contents);
			LogMessage("Latest settings saved to latest.json");
		}
		catch (Exception ex)
		{
			LogMessage("Error saving latest settings: " + ex.Message);
		}
	}

	private bool LoadLatestSettings()
	{
		try
		{
			if (!File.Exists(_latestSettingsFilePath))
			{
				return false;
			}
			string json = File.ReadAllText(_latestSettingsFilePath);
			ProfileData profileData = JsonSerializer.Deserialize<ProfileData>(json);
			if (profileData == null)
			{
				LogMessage("Failed to parse latest.json, using fallback");
				return false;
			}
			_updatingControls = true;
			if (!string.IsNullOrEmpty(profileData.TemplateFilePath) && File.Exists(profileData.TemplateFilePath))
			{
				Layout1PathTextBox.Text = profileData.TemplateFilePath;
				LoadPreviewImage(OutputPreview, profileData.TemplateFilePath);
			}
			if (!string.IsNullOrEmpty(profileData.InputFolder))
			{
				string text = profileData.InputFolder;
				string fileName = Path.GetFileName(text);
				if (Regex.IsMatch(fileName, "^\\d{2}-\\d{2}-\\d{4}$"))
				{
					string text2 = Path.GetDirectoryName(text) ?? "";
					if (!string.IsNullOrEmpty(text2) && Directory.Exists(text2))
					{
						string path = DateTime.Now.ToString("dd-MM-yyyy");
						string text3 = Path.Combine(text2, path);
						if (!Directory.Exists(text3))
						{
							Directory.CreateDirectory(text3);
							LogMessage("Created date folder: " + text3);
						}
						text = text3;
						SaveInputFolder(text2);
					}
				}
				InputFolderTextBox.Text = text;
				if (Directory.Exists(text))
				{
					SetupInputFolderWatcher(text);
					LoadInputFolderImages();
					ApplyInitialPositioningForMode();
					if (_inputFolderImages.Count > 0 && !string.IsNullOrEmpty(Layout1PathTextBox.Text) && File.Exists(Layout1PathTextBox.Text))
					{
						_currentImageIndex = 0;
						if (_imageCountMode == 1)
						{
							_updatingControls = true;
							PositionXSlider.Value = 0.0;
							PositionYSlider.Value = 0.0;
							ScaleSlider.Value = 50.0;
							PositionXTextBox.Text = "0";
							PositionYTextBox.Text = "0";
							ScaleTextBox.Text = "50";
							_previousImageScale = 50f;
							_updatingControls = false;
							LoadAndDisplayImage(_inputFolderImages[0]);
							UpdatePreview();
						}
						else
						{
							LoadAndDisplayMultipleImages();
						}
					}
				}
			}
			if (!string.IsNullOrEmpty(profileData.OutputFolder))
			{
				OutputFolderTextBox.Text = profileData.OutputFolder;
			}
			if (profileData.Width > 0 && profileData.Height > 0)
			{
				ImageWidthTextBox.Text = profileData.Width.ToString();
				ImageHeightTextBox.Text = profileData.Height.ToString();
				_fixedImageWidth = profileData.Width;
				_fixedImageHeight = profileData.Height;
			}
			_isGrayscaleEnabled = profileData.IsGrayscaleEnabled;
			if (PositionXSlider != null)
			{
				PositionXSlider.Value = profileData.PositionX;
				PositionXTextBox.Text = profileData.PositionX.ToString();
			}
			if (PositionYSlider != null)
			{
				PositionYSlider.Value = profileData.PositionY;
				PositionYTextBox.Text = profileData.PositionY.ToString();
			}
			if (ScaleSlider != null)
			{
				ScaleSlider.Value = profileData.Scale;
				ScaleTextBox.Text = profileData.Scale.ToString();
				_previousImageScale = profileData.Scale;
			}
			if (profileData.PreviewZoomPercent > 0.0)
			{
				double val = profileData.PreviewZoomPercent / 100.0;
				val = Math.Max(0.1, Math.Min(10.0, val));
				_zoomLevel = val;
				UpdateZoom();
			}
			if (!string.IsNullOrEmpty(profileData.SelectedLayout))
			{
				_selectedLayout = profileData.SelectedLayout.Trim();
				System.Windows.Controls.Button layoutButtonFromName = GetLayoutButtonFromName(profileData.SelectedLayout);
				if (_activeLayoutButton != null)
				{
					_activeLayoutButton.Background = new SolidColorBrush(Colors.White);
				}
				_activeLayoutButton = null;
				if (layoutButtonFromName != null)
				{
					layoutButtonFromName.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(173, 216, 230));
					_activeLayoutButton = layoutButtonFromName;
				}
				if (_previewUpdateTimer != null)
				{
					_previewUpdateTimer.Stop();
					_previewUpdateTimer.Start();
				}
			}
			if (profileData.ImageCountMode >= 1 && profileData.ImageCountMode <= 3)
			{
				_imageCountMode = profileData.ImageCountMode;
				System.Windows.Controls.Button button = null;
				if (_imageCountMode == 1 && SingleImageButton != null)
				{
					button = SingleImageButton;
				}
				else if (_imageCountMode == 2 && TwoImageButton != null)
				{
					button = TwoImageButton;
				}
				else if (_imageCountMode == 3 && ThreeImageButton != null)
				{
					button = ThreeImageButton;
				}
				if (button != null)
				{
					if (_activeImageCountButton != null)
					{
						_activeImageCountButton.Background = new SolidColorBrush(Colors.White);
					}
					button.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(173, 216, 230));
					_activeImageCountButton = button;
					UpdateImageSectionVisibility();
				}
			}
			if (profileData.SecondImageWidth > 0 && profileData.SecondImageHeight > 0)
			{
				SecondImageWidthTextBox.Text = profileData.SecondImageWidth.ToString();
				SecondImageHeightTextBox.Text = profileData.SecondImageHeight.ToString();
				_fixedSecondImageWidth = profileData.SecondImageWidth;
				_fixedSecondImageHeight = profileData.SecondImageHeight;
			}
			_isSecondImageGrayscaleEnabled = profileData.IsSecondImageGrayscaleEnabled;
			if (SecondImagePositionXSlider != null)
			{
				SecondImagePositionXSlider.Value = profileData.SecondImagePositionX;
				SecondImagePositionXTextBox.Text = profileData.SecondImagePositionX.ToString();
			}
			if (SecondImagePositionYSlider != null)
			{
				SecondImagePositionYSlider.Value = profileData.SecondImagePositionY;
				SecondImagePositionYTextBox.Text = profileData.SecondImagePositionY.ToString();
			}
			if (SecondImageScaleSlider != null)
			{
				SecondImageScaleSlider.Value = profileData.SecondImageScale;
				SecondImageScaleTextBox.Text = profileData.SecondImageScale.ToString();
				_previousSecondImageScale = profileData.SecondImageScale;
			}
			if (profileData.ThirdImageWidth > 0 && profileData.ThirdImageHeight > 0)
			{
				ThirdImageWidthTextBox.Text = profileData.ThirdImageWidth.ToString();
				ThirdImageHeightTextBox.Text = profileData.ThirdImageHeight.ToString();
				_fixedThirdImageWidth = profileData.ThirdImageWidth;
				_fixedThirdImageHeight = profileData.ThirdImageHeight;
			}
			_isThirdImageGrayscaleEnabled = profileData.IsThirdImageGrayscaleEnabled;
			if (ThirdImagePositionXSlider != null)
			{
				ThirdImagePositionXSlider.Value = profileData.ThirdImagePositionX;
				ThirdImagePositionXTextBox.Text = profileData.ThirdImagePositionX.ToString();
			}
			if (ThirdImagePositionYSlider != null)
			{
				ThirdImagePositionYSlider.Value = profileData.ThirdImagePositionY;
				ThirdImagePositionYTextBox.Text = profileData.ThirdImagePositionY.ToString();
			}
			if (ThirdImageScaleSlider != null)
			{
				ThirdImageScaleSlider.Value = profileData.ThirdImageScale;
				ThirdImageScaleTextBox.Text = profileData.ThirdImageScale.ToString();
				_previousThirdImageScale = profileData.ThirdImageScale;
			}
			_updatingControls = false;
			LogMessage("Latest settings loaded from latest.json");
			return true;
		}
		catch (Exception ex)
		{
			LogMessage("Error loading latest settings: " + ex.Message);
			_updatingControls = false;
			return false;
		}
	}

	private void MainWindow_Closing(object sender, CancelEventArgs e)
	{
		_templateFolderWatcher?.Dispose();
		_templateFolderWatcher = null;
		SaveLatestSettings();
	}

	private void StartMonitoring_Click(object sender, RoutedEventArgs e)
	{
		if (string.IsNullOrWhiteSpace(Layout1PathTextBox.Text) || !File.Exists(Layout1PathTextBox.Text))
		{
			System.Windows.MessageBox.Show("Please select a valid Frame Image.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		if (string.IsNullOrWhiteSpace(InputFolderTextBox.Text) || !Directory.Exists(InputFolderTextBox.Text))
		{
			System.Windows.MessageBox.Show("Please select a valid Input Folder.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		if (string.IsNullOrWhiteSpace(OutputFolderTextBox.Text) || !Directory.Exists(OutputFolderTextBox.Text))
		{
			System.Windows.MessageBox.Show("Please select a valid Output Folder.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		if (_useInternalPrintFormat && string.IsNullOrWhiteSpace(_selectedLayout))
		{
			System.Windows.MessageBox.Show("Please select the page layout format first !!!", "No Layout Selected", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		try
		{
			_compositorService = new ImageCompositorService(Layout1PathTextBox.Text, OutputFolderTextBox.Text);
			if (_fileWatcher == null || _fileWatcher.Path != InputFolderTextBox.Text)
			{
				SetupInputFolderWatcher(InputFolderTextBox.Text);
			}
			else
			{
				_fileWatcher.EnableRaisingEvents = true;
			}
			if (!string.IsNullOrWhiteSpace(OutputFolderTextBox.Text) && Directory.Exists(OutputFolderTextBox.Text))
			{
				if (_outputFileWatcher != null)
				{
					_outputFileWatcher.EnableRaisingEvents = false;
					_outputFileWatcher.Created -= OutputFileWatcher_Created;
					_outputFileWatcher.Changed -= OutputFileWatcher_Changed;
					_outputFileWatcher.Error -= OutputFileWatcher_Error;
					_outputFileWatcher.Dispose();
				}
				_outputFileWatcher = new FileSystemWatcher(OutputFolderTextBox.Text)
				{
					NotifyFilter = (NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime),
					Filter = "*.*",
					EnableRaisingEvents = false,
					IncludeSubdirectories = false,
					InternalBufferSize = 65536
				};
				_outputFileWatcher.Created += OutputFileWatcher_Created;
				_outputFileWatcher.Changed += OutputFileWatcher_Changed;
				_outputFileWatcher.Error += OutputFileWatcher_Error;
				LogMessage("Output folder watcher configured for: " + OutputFolderTextBox.Text);
			}
			_autoPrintLayout = _selectedLayout;
			LogMessage("Auto print layout format saved: " + _autoPrintLayout);
			_processedFiles.Clear();
			_printedFiles.Clear();
			_displayedPreviewImages.Clear();
			LogMessage("Processing all existing images in input folder...");
			ProcessAllImagesInFolder();
			_fileWatcher.EnableRaisingEvents = true;
			if (_outputFileWatcher != null)
			{
				_outputFileWatcher.EnableRaisingEvents = true;
				LogMessage("Output folder watcher enabled - monitoring for new images in real-time");
			}
			StartButton.IsEnabled = false;
			StopButton.IsEnabled = true;
			LogMessage("Started monitoring: " + InputFolderTextBox.Text);
			LogMessage("Output folder: " + OutputFolderTextBox.Text);
			LogMessage("Auto print active - new images will be printed automatically with " + _autoPrintLayout + " layout");
		}
		catch (Exception ex)
		{
			System.Windows.MessageBox.Show("Error starting monitoring: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
			LogMessage("Error: " + ex.Message);
		}
	}

	private void StopMonitoring_Click(object sender, RoutedEventArgs e)
	{
		if (_fileWatcher != null)
		{
			_fileWatcher.EnableRaisingEvents = false;
			_fileWatcher.Dispose();
			_fileWatcher = null;
		}
		if (_outputFileWatcher != null)
		{
			_outputFileWatcher.EnableRaisingEvents = false;
			_outputFileWatcher.Dispose();
			_outputFileWatcher = null;
		}
		StartButton.IsEnabled = true;
		StopButton.IsEnabled = false;
		LogMessage("Stopped monitoring input folder.");
	}

	private System.Windows.Controls.Button? GetLayoutButtonFromName(string? layoutName)
	{
		if (string.IsNullOrWhiteSpace(layoutName))
		{
			return null;
		}
		string a = layoutName.Trim();
		if (string.Equals(a, "A4", StringComparison.OrdinalIgnoreCase))
		{
			return A4Button;
		}
		if (string.Equals(a, "Legal", StringComparison.OrdinalIgnoreCase))
		{
			return LegalButton;
		}
		if (string.Equals(a, "Letter", StringComparison.OrdinalIgnoreCase))
		{
			return LetterButton;
		}
		if (string.Equals(a, "Half letter", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "Halfletter", StringComparison.OrdinalIgnoreCase))
		{
			return HalfLetterButton;
		}
		return null;
	}

	private void LayoutSizeButton_Click(object sender, RoutedEventArgs e)
	{
		if (!(sender is System.Windows.Controls.Button button))
		{
			return;
		}
		System.Windows.Controls.Button capturedButton = button;
		((DispatcherObject)System.Windows.Application.Current).Dispatcher.BeginInvoke((Delegate)(Action)delegate
		{
			if (_activeLayoutButton == capturedButton)
			{
				capturedButton.Background = new SolidColorBrush(Colors.White);
				_activeLayoutButton = null;
				_selectedLayout = "";
			}
			else
			{
				if (_activeLayoutButton != null)
				{
					_activeLayoutButton.Background = new SolidColorBrush(Colors.White);
				}
				capturedButton.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(173, 216, 230));
				_activeLayoutButton = capturedButton;
				_selectedLayout = capturedButton.Content?.ToString()?.Trim() ?? "";
			}
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}, (DispatcherPriority)9, Array.Empty<object>());
	}

	private void ImageCountButton_Click(object sender, RoutedEventArgs e)
	{
		if (!(sender is System.Windows.Controls.Button button))
		{
			return;
		}
		int imageCountMode = 1;
		if (button == SingleImageButton)
		{
			imageCountMode = 1;
		}
		else if (button == TwoImageButton)
		{
			imageCountMode = 2;
		}
		else if (button == ThreeImageButton)
		{
			imageCountMode = 3;
		}
		if (_activeImageCountButton == button)
		{
			return;
		}
		if (_activeImageCountButton != null)
		{
			_activeImageCountButton.Background = new SolidColorBrush(Colors.White);
		}
		button.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(173, 216, 230));
		_activeImageCountButton = button;
		_imageCountMode = imageCountMode;
		UpdateImageSectionVisibility();
		ResetDashboardValues();
		if (!string.IsNullOrEmpty(InputFolderTextBox.Text) && Directory.Exists(InputFolderTextBox.Text))
		{
			LoadInputFolderImages();
			ApplyInitialPositioningForMode();
			if (_inputFolderImages.Count > 0 && !string.IsNullOrEmpty(Layout1PathTextBox.Text) && File.Exists(Layout1PathTextBox.Text))
			{
				_currentImageIndex = 0;
				if (_imageCountMode == 1)
				{
					LoadAndDisplayImage(_inputFolderImages[0]);
				}
				else
				{
					LoadAndDisplayMultipleImages();
				}
			}
		}
		else if (_inputFolderImages.Count > 0)
		{
			_currentImageIndex = -1;
			NextImage_Click(null, null);
		}
		else if (!string.IsNullOrEmpty(_currentInputImagePath))
		{
			UpdatePreview();
		}
	}

	private void ResetDashboardValues()
	{
		_updatingControls = true;
		PositionXSlider.Value = 0.0;
		PositionYSlider.Value = 0.0;
		PositionXTextBox.Text = "0";
		PositionYTextBox.Text = "0";
		ScaleSlider.Value = 100.0;
		ScaleTextBox.Text = "100";
		_fixedImageWidth = 0;
		_fixedImageHeight = 0;
		ImageWidthTextBox.Text = "";
		ImageHeightTextBox.Text = "";
		_isGrayscaleEnabled = false;
		SecondImagePositionXSlider.Value = 0.0;
		SecondImagePositionYSlider.Value = 0.0;
		SecondImagePositionXTextBox.Text = "0";
		SecondImagePositionYTextBox.Text = "0";
		SecondImageScaleSlider.Value = 100.0;
		SecondImageScaleTextBox.Text = "100";
		_fixedSecondImageWidth = 0;
		_fixedSecondImageHeight = 0;
		SecondImageWidthTextBox.Text = "";
		SecondImageHeightTextBox.Text = "";
		_isSecondImageGrayscaleEnabled = false;
		ThirdImagePositionXSlider.Value = 0.0;
		ThirdImagePositionYSlider.Value = 0.0;
		ThirdImagePositionXTextBox.Text = "0";
		ThirdImagePositionYTextBox.Text = "0";
		ThirdImageScaleSlider.Value = 100.0;
		ThirdImageScaleTextBox.Text = "100";
		_fixedThirdImageWidth = 0;
		_fixedThirdImageHeight = 0;
		ThirdImageWidthTextBox.Text = "";
		ThirdImageHeightTextBox.Text = "";
		_isThirdImageGrayscaleEnabled = false;
		_updatingControls = false;
	}

	private void ApplyInitialPositioningForMode()
	{
		if (_inputFolderImages.Count != 0)
		{
			_updatingControls = true;
			if (_imageCountMode == 2)
			{
				PositionXSlider.Value = 0.0;
				PositionYSlider.Value = 0.0;
				PositionXTextBox.Text = "0";
				PositionYTextBox.Text = "0";
				ScaleSlider.Value = 100.0;
				ScaleTextBox.Text = "100";
				SecondImagePositionXSlider.Value = 200.0;
				SecondImagePositionYSlider.Value = 0.0;
				SecondImagePositionXTextBox.Text = "200";
				SecondImagePositionYTextBox.Text = "0";
				SecondImageScaleSlider.Value = 25.0;
				SecondImageScaleTextBox.Text = "25";
			}
			else if (_imageCountMode == 3)
			{
				PositionXSlider.Value = -300.0;
				PositionYSlider.Value = -300.0;
				PositionXTextBox.Text = "-300";
				PositionYTextBox.Text = "-300";
				ScaleSlider.Value = 100.0;
				ScaleTextBox.Text = "100";
				SecondImagePositionXSlider.Value = 300.0;
				SecondImagePositionYSlider.Value = -300.0;
				SecondImagePositionXTextBox.Text = "300";
				SecondImagePositionYTextBox.Text = "-300";
				SecondImageScaleSlider.Value = 25.0;
				SecondImageScaleTextBox.Text = "25";
				ThirdImagePositionXSlider.Value = 0.0;
				ThirdImagePositionYSlider.Value = 300.0;
				ThirdImagePositionXTextBox.Text = "0";
				ThirdImagePositionYTextBox.Text = "300";
				ThirdImageScaleSlider.Value = 25.0;
				ThirdImageScaleTextBox.Text = "25";
			}
			_updatingControls = false;
		}
	}

	private void UpdateImageSectionVisibility()
	{
		if (SecondImageSection != null && ThirdImageSection != null)
		{
			switch (_imageCountMode)
			{
			case 1:
				SecondImageSection.Visibility = Visibility.Collapsed;
				ThirdImageSection.Visibility = Visibility.Collapsed;
				break;
			case 2:
				SecondImageSection.Visibility = Visibility.Visible;
				ThirdImageSection.Visibility = Visibility.Collapsed;
				break;
			case 3:
				SecondImageSection.Visibility = Visibility.Visible;
				ThirdImageSection.Visibility = Visibility.Visible;
				break;
			}
		}
	}

	private void PrintCurrentTemplate_Click(object sender, RoutedEventArgs e)
	{
		if (_useInternalPrintFormat && string.IsNullOrWhiteSpace(_selectedLayout))
		{
			System.Windows.MessageBox.Show("Please select the page layout format first !!!", "No Layout Selected", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		if (string.IsNullOrWhiteSpace(OutputFolderTextBox.Text) || !Directory.Exists(OutputFolderTextBox.Text))
		{
			System.Windows.MessageBox.Show("Please select an output folder first.", "No Output Folder", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		if (string.IsNullOrEmpty(_currentInputImagePath) || !File.Exists(_currentInputImagePath))
		{
			System.Windows.MessageBox.Show("Please load an image first.", "No Image", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		if (string.IsNullOrWhiteSpace(Layout1PathTextBox.Text) || !File.Exists(Layout1PathTextBox.Text))
		{
			System.Windows.MessageBox.Show("Please load a frame image first.", "No Frame", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		try
		{
			if (_compositorService == null)
			{
				_compositorService = new ImageCompositorService(Layout1PathTextBox.Text, OutputFolderTextBox.Text);
			}
			else
			{
				_compositorService = new ImageCompositorService(Layout1PathTextBox.Text, OutputFolderTextBox.Text);
			}
			string text;
			if (_imageCountMode == 1)
			{
				int positionX = (int)PositionXSlider.Value;
				int positionY = (int)PositionYSlider.Value;
				float scale = (float)ScaleSlider.Value;
				(int effectiveFixedWidth, int effectiveFixedHeight, float effectiveScale) tuple = CalculateEffectiveSize(_fixedImageWidth, _fixedImageHeight, scale);
				int item = tuple.effectiveFixedWidth;
				int item2 = tuple.effectiveFixedHeight;
				float item3 = tuple.effectiveScale;
				int? paperWidth = null;
				int? paperHeight = null;
				if (_useInternalPrintFormat && !string.IsNullOrWhiteSpace(_selectedLayout))
				{
					(int widthPixels, int heightPixels) paperSizePixelsForLayout = GetPaperSizePixelsForLayout(_selectedLayout);
					int item4 = paperSizePixelsForLayout.widthPixels;
					int item5 = paperSizePixelsForLayout.heightPixels;
					paperWidth = item4;
					paperHeight = item5;
				}
				text = _compositorService.CompositeImage(_currentInputImagePath, positionX, positionY, item3, item, item2, _isGrayscaleEnabled, paperWidth, paperHeight);
			}
			else
			{
				List<(string, int, int, float, int, int, bool)> list = new List<(string, int, int, float, int, int, bool)>();
				if (!string.IsNullOrEmpty(_currentInputImagePath) && File.Exists(_currentInputImagePath))
				{
					int item6 = (int)PositionXSlider.Value;
					int item7 = (int)PositionYSlider.Value;
					float item8 = (float)ScaleSlider.Value;
					list.Add((_currentInputImagePath, item6, item7, item8, _fixedImageWidth, _fixedImageHeight, _isGrayscaleEnabled));
				}
				if (_imageCountMode >= 2 && !string.IsNullOrEmpty(_currentSecondImagePath) && File.Exists(_currentSecondImagePath))
				{
					int item9 = (int)SecondImagePositionXSlider.Value;
					int item10 = (int)SecondImagePositionYSlider.Value;
					float item11 = (float)SecondImageScaleSlider.Value;
					list.Add((_currentSecondImagePath, item9, item10, item11, _fixedSecondImageWidth, _fixedSecondImageHeight, _isSecondImageGrayscaleEnabled));
				}
				if (_imageCountMode == 3 && !string.IsNullOrEmpty(_currentThirdImagePath) && File.Exists(_currentThirdImagePath))
				{
					int item12 = (int)ThirdImagePositionXSlider.Value;
					int item13 = (int)ThirdImagePositionYSlider.Value;
					float item14 = (float)ThirdImageScaleSlider.Value;
					list.Add((_currentThirdImagePath, item12, item13, item14, _fixedThirdImageWidth, _fixedThirdImageHeight, _isThirdImageGrayscaleEnabled));
				}
				if (list.Count == 0)
				{
					System.Windows.MessageBox.Show("No images loaded to composite.", "No Images", MessageBoxButton.OK, MessageBoxImage.Exclamation);
					return;
				}
				int? paperWidth2 = null;
				int? paperHeight2 = null;
				if (_useInternalPrintFormat && !string.IsNullOrWhiteSpace(_selectedLayout))
				{
					(int widthPixels, int heightPixels) paperSizePixelsForLayout2 = GetPaperSizePixelsForLayout(_selectedLayout);
					int item15 = paperSizePixelsForLayout2.widthPixels;
					int item16 = paperSizePixelsForLayout2.heightPixels;
					paperWidth2 = item15;
					paperHeight2 = item16;
				}
				text = _compositorService.CompositeMultipleImages(list, paperWidth2, paperHeight2);
			}
			if (!string.IsNullOrEmpty(text) && File.Exists(text))
			{
				LogMessage("Generated composite image: " + Path.GetFileName(text));
				try
				{
					Thread.Sleep(300);
					PrintImage(text, _selectedLayout);
					LogMessage($"Printed current template: {Path.GetFileName(text)} with {_selectedLayout} layout");
					return;
				}
				catch (Exception ex)
				{
					System.Windows.MessageBox.Show("Image saved but printing failed: " + ex.Message + "\n\nFile: " + Path.GetFileName(text), "Print Error", MessageBoxButton.OK, MessageBoxImage.Exclamation);
					LogMessage("Error printing " + Path.GetFileName(text) + ": " + ex.Message);
					return;
				}
			}
			System.Windows.MessageBox.Show("Failed to save the image. Please check the output folder.", "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
		}
		catch (Exception ex2)
		{
			System.Windows.MessageBox.Show("Error printing template: " + ex2.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
			LogMessage("Print error: " + ex2.Message);
		}
	}

	private void JustSaveCurrentTemplate_Click(object sender, RoutedEventArgs e)
	{
		if (_useInternalPrintFormat && string.IsNullOrWhiteSpace(_selectedLayout))
		{
			System.Windows.MessageBox.Show("Please select the page layout format first !!!", "No Layout Selected", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		if (string.IsNullOrWhiteSpace(OutputFolderTextBox.Text) || !Directory.Exists(OutputFolderTextBox.Text))
		{
			System.Windows.MessageBox.Show("Please select an output folder first.", "No Output Folder", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		if (string.IsNullOrWhiteSpace(_currentInputImagePath) || !File.Exists(_currentInputImagePath))
		{
			System.Windows.MessageBox.Show("Please load an image first.", "No Image", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		if (string.IsNullOrWhiteSpace(Layout1PathTextBox.Text) || !File.Exists(Layout1PathTextBox.Text))
		{
			System.Windows.MessageBox.Show("Please load a frame image first.", "No Frame", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		try
		{
			if (_compositorService == null)
			{
				_compositorService = new ImageCompositorService(Layout1PathTextBox.Text, OutputFolderTextBox.Text);
			}
			else
			{
				_compositorService = new ImageCompositorService(Layout1PathTextBox.Text, OutputFolderTextBox.Text);
			}
			string text;
			if (_imageCountMode == 1)
			{
				int positionX = (int)PositionXSlider.Value;
				int positionY = (int)PositionYSlider.Value;
				float scale = (float)ScaleSlider.Value;
				(int effectiveFixedWidth, int effectiveFixedHeight, float effectiveScale) tuple = CalculateEffectiveSize(_fixedImageWidth, _fixedImageHeight, scale);
				int item = tuple.effectiveFixedWidth;
				int item2 = tuple.effectiveFixedHeight;
				float item3 = tuple.effectiveScale;
				(int widthPixels, int heightPixels) paperSizePixelsForLayout = GetPaperSizePixelsForLayout(_selectedLayout);
				int item4 = paperSizePixelsForLayout.widthPixels;
				int item5 = paperSizePixelsForLayout.heightPixels;
				text = _compositorService.CompositeImage(_currentInputImagePath, positionX, positionY, item3, item, item2, _isGrayscaleEnabled, item4, item5);
			}
			else
			{
				List<(string, int, int, float, int, int, bool)> list = new List<(string, int, int, float, int, int, bool)>();
				if (!string.IsNullOrEmpty(_currentInputImagePath) && File.Exists(_currentInputImagePath))
				{
					int item6 = (int)PositionXSlider.Value;
					int item7 = (int)PositionYSlider.Value;
					float item8 = (float)ScaleSlider.Value;
					list.Add((_currentInputImagePath, item6, item7, item8, _fixedImageWidth, _fixedImageHeight, _isGrayscaleEnabled));
				}
				if (_imageCountMode >= 2 && !string.IsNullOrEmpty(_currentSecondImagePath) && File.Exists(_currentSecondImagePath))
				{
					int item9 = (int)SecondImagePositionXSlider.Value;
					int item10 = (int)SecondImagePositionYSlider.Value;
					float item11 = (float)SecondImageScaleSlider.Value;
					list.Add((_currentSecondImagePath, item9, item10, item11, _fixedSecondImageWidth, _fixedSecondImageHeight, _isSecondImageGrayscaleEnabled));
				}
				if (_imageCountMode == 3 && !string.IsNullOrEmpty(_currentThirdImagePath) && File.Exists(_currentThirdImagePath))
				{
					int item12 = (int)ThirdImagePositionXSlider.Value;
					int item13 = (int)ThirdImagePositionYSlider.Value;
					float item14 = (float)ThirdImageScaleSlider.Value;
					list.Add((_currentThirdImagePath, item12, item13, item14, _fixedThirdImageWidth, _fixedThirdImageHeight, _isThirdImageGrayscaleEnabled));
				}
				if (list.Count == 0)
				{
					System.Windows.MessageBox.Show("No images loaded to composite.", "No Images", MessageBoxButton.OK, MessageBoxImage.Exclamation);
					return;
				}
				(int widthPixels, int heightPixels) paperSizePixelsForLayout2 = GetPaperSizePixelsForLayout(_selectedLayout);
				int item15 = paperSizePixelsForLayout2.widthPixels;
				int item16 = paperSizePixelsForLayout2.heightPixels;
				text = _compositorService.CompositeMultipleImages(list, item15, item16);
			}
			if (!string.IsNullOrEmpty(text) && File.Exists(text))
			{
				LogMessage("Template saved to output folder: " + Path.GetFileName(text));
			}
			else
			{
				System.Windows.MessageBox.Show("Failed to save the image. Please check the output folder.", "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
			}
		}
		catch (Exception ex)
		{
			System.Windows.MessageBox.Show("Error saving template: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
			LogMessage("Save error: " + ex.Message);
		}
	}

	private void SteamDeckMapping_Click(object sender, RoutedEventArgs e)
	{
		string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
		string text = Path.Combine(baseDirectory, "profile");
		if (!Directory.Exists(text))
		{
			Directory.CreateDirectory(text);
		}
		SteamDeckMappingWindow steamDeckMappingWindow = new SteamDeckMappingWindow(text, baseDirectory)
		{
			Owner = this
		};
		steamDeckMappingWindow.ShowDialog();
		LoadSteamDeckMappings();
	}

	private void LoadSteamDeckMappings()
	{
		_steamDeckMappings.Clear();
		string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
		string path = Path.Combine(baseDirectory, "steamdeck_mapping.json");
		if (!File.Exists(path))
		{
			return;
		}
		try
		{
			string json = File.ReadAllText(path);
			Dictionary<string, string> dictionary = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
			if (dictionary == null)
			{
				return;
			}
			foreach (KeyValuePair<string, string> item in dictionary)
			{
				if (!string.IsNullOrWhiteSpace(item.Key))
				{
					_steamDeckMappings[item.Key] = item.Value ?? "";
				}
			}
		}
		catch
		{
		}
	}

	private void TestProcess_Click(object sender, RoutedEventArgs e)
	{
		if (string.IsNullOrEmpty(_currentInputImagePath) || !File.Exists(_currentInputImagePath))
		{
			System.Windows.MessageBox.Show("Please load a test photo first.", "No Photo", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		if (string.IsNullOrWhiteSpace(Layout1PathTextBox.Text) || !File.Exists(Layout1PathTextBox.Text))
		{
			System.Windows.MessageBox.Show("Please load a frame image first.", "No Frame", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		try
		{
			string text = Path.Combine(Path.GetTempPath(), "FrameCompositorTest");
			if (!Directory.Exists(text))
			{
				Directory.CreateDirectory(text);
			}
			using ImageCompositorService imageCompositorService = new ImageCompositorService(Layout1PathTextBox.Text, text);
			int positionX = (int)PositionXSlider.Value;
			int positionY = (int)PositionYSlider.Value;
			float scalePercent = (float)ScaleSlider.Value;
			string text2 = imageCompositorService.CompositeImage(_currentInputImagePath, positionX, positionY, scalePercent, _fixedImageWidth, _fixedImageHeight);
			if (File.Exists(text2))
			{
				LoadPreviewImage(OutputPreview, text2);
				LogMessage("Test processed successfully: " + Path.GetFileName(text2));
				System.Windows.Forms.SaveFileDialog saveFileDialog = new System.Windows.Forms.SaveFileDialog
				{
					Filter = "PNG Image|*.png|JPEG Image|*.jpg|Bitmap Image|*.bmp",
					FileName = $"TestResult_{DateTime.Now:yyyyMMdd_HHmmss}"
				};
				if (saveFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
				{
					File.Copy(text2, saveFileDialog.FileName, overwrite: true);
					LogMessage("Test result saved to: " + saveFileDialog.FileName);
				}
			}
		}
		catch (Exception ex)
		{
			System.Windows.MessageBox.Show("Test processing error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
			LogMessage("Test error: " + ex.Message);
		}
	}

	private void SetupInputFolderWatcher(string folderPath)
	{
		try
		{
			if (_fileWatcher != null)
			{
				_fileWatcher.EnableRaisingEvents = false;
				_fileWatcher.Created -= FileWatcher_Created;
				_fileWatcher.Changed -= FileWatcher_Changed;
				_fileWatcher.Error -= FileWatcher_Error;
				_fileWatcher.Dispose();
			}
			_fileWatcher = new FileSystemWatcher(folderPath)
			{
				NotifyFilter = (NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime),
				Filter = "*.*",
				EnableRaisingEvents = true,
				IncludeSubdirectories = false
			};
			_fileWatcher.Created += FileWatcher_Created;
			_fileWatcher.Changed += FileWatcher_Changed;
			_fileWatcher.Error += FileWatcher_Error;
			LogMessage("Input folder watcher configured for: " + folderPath);
		}
		catch (Exception ex)
		{
			LogMessage("Error setting up input folder watcher: " + ex.Message);
		}
	}

	private void FileWatcher_Created(object sender, FileSystemEventArgs e)
	{
		((DispatcherObject)this).Dispatcher.InvokeAsync((Action)delegate
		{
			try
			{
				string value = Path.GetExtension(e.FullPath).ToLower();
				string[] source = new string[5] { ".jpg", ".jpeg", ".png", ".bmp", ".gif" };
				if (source.Contains(value))
				{
					LogMessage("New image detected: " + Path.GetFileName(e.FullPath));
					if (_imageCountMode == 1)
					{
						Task.Delay(500).ContinueWith(delegate
						{
							((DispatcherObject)this).Dispatcher.InvokeAsync((Action)delegate
							{
								if (File.Exists(e.FullPath))
								{
									LoadAndDisplayImage(e.FullPath);
									LogMessage("New image displayed in preview: " + Path.GetFileName(e.FullPath));
								}
							});
						});
					}
					if (_compositorService != null)
					{
						ProcessImage(e.FullPath);
					}
				}
			}
			catch (Exception ex)
			{
				LogMessage("Error handling new image " + Path.GetFileName(e.FullPath) + ": " + ex.Message);
			}
		});
	}

	private void FileWatcher_Changed(object sender, FileSystemEventArgs e)
	{
		((DispatcherObject)this).Dispatcher.InvokeAsync((Action)delegate
		{
			try
			{
				string value = Path.GetExtension(e.FullPath).ToLower();
				string[] source = new string[5] { ".jpg", ".jpeg", ".png", ".bmp", ".gif" };
				if (source.Contains(value))
				{
					if (_imageCountMode == 1 && !_processedFiles.Contains(e.FullPath))
					{
						Task.Delay(500).ContinueWith(delegate
						{
							((DispatcherObject)this).Dispatcher.InvokeAsync((Action)delegate
							{
								if (File.Exists(e.FullPath))
								{
									LoadAndDisplayImage(e.FullPath);
									LogMessage("Updated image displayed in preview: " + Path.GetFileName(e.FullPath));
								}
							});
						});
					}
					if (_compositorService != null && !_processedFiles.Contains(e.FullPath))
					{
						ProcessImage(e.FullPath);
					}
				}
			}
			catch (Exception ex)
			{
				LogMessage("Error handling changed image " + Path.GetFileName(e.FullPath) + ": " + ex.Message);
			}
		});
	}

	private void FileWatcher_Error(object sender, ErrorEventArgs e)
	{
		((DispatcherObject)this).Dispatcher.Invoke((Action)delegate
		{
			LogMessage("File watcher error: " + e.GetException().Message);
		});
	}

	private void OutputFileWatcher_Created(object sender, FileSystemEventArgs e)
	{
		string value = Path.GetExtension(e.FullPath).ToLower();
		string[] source = new string[5] { ".jpg", ".jpeg", ".png", ".bmp", ".gif" };
		if (!source.Contains(value))
		{
			return;
		}
		((DispatcherObject)this).Dispatcher.InvokeAsync((Action)delegate
		{
			try
			{
				if (!_printedFiles.Contains(e.FullPath))
				{
					LogMessage("New image detected in output folder: " + Path.GetFileName(e.FullPath));
					PrintImage(e.FullPath);
				}
				if (_imageCountMode == 1 && !_displayedPreviewImages.Contains(e.FullPath))
				{
					Task.Delay(300).ContinueWith(delegate
					{
						((DispatcherObject)this).Dispatcher.InvokeAsync((Action)delegate
						{
							if (File.Exists(e.FullPath) && !_displayedPreviewImages.Contains(e.FullPath))
							{
								LoadPreviewImage(OutputPreview, e.FullPath);
								_displayedPreviewImages.Add(e.FullPath);
								LogMessage("New image displayed in preview: " + Path.GetFileName(e.FullPath));
							}
						});
					});
				}
			}
			catch (Exception ex)
			{
				LogMessage("Error handling new image " + Path.GetFileName(e.FullPath) + ": " + ex.Message);
			}
		});
	}

	private void OutputFileWatcher_Changed(object sender, FileSystemEventArgs e)
	{
		string value = Path.GetExtension(e.FullPath).ToLower();
		string[] source = new string[5] { ".jpg", ".jpeg", ".png", ".bmp", ".gif" };
		if (!source.Contains(value))
		{
			return;
		}
		((DispatcherObject)this).Dispatcher.InvokeAsync((Action)delegate
		{
			try
			{
				if (!_printedFiles.Contains(e.FullPath))
				{
					Task.Delay(500).ContinueWith(delegate
					{
						((DispatcherObject)this).Dispatcher.InvokeAsync((Action)delegate
						{
							if (!_printedFiles.Contains(e.FullPath) && File.Exists(e.FullPath))
							{
								LogMessage("Image file updated in output folder: " + Path.GetFileName(e.FullPath));
								PrintImage(e.FullPath);
							}
							if (_imageCountMode == 1 && File.Exists(e.FullPath))
							{
								LoadPreviewImage(OutputPreview, e.FullPath);
								if (!_displayedPreviewImages.Contains(e.FullPath))
								{
									_displayedPreviewImages.Add(e.FullPath);
									LogMessage("Updated image displayed in preview: " + Path.GetFileName(e.FullPath));
								}
							}
						});
					});
				}
			}
			catch (Exception ex)
			{
				LogMessage("Error handling changed image " + Path.GetFileName(e.FullPath) + ": " + ex.Message);
			}
		});
	}

	private void OutputFileWatcher_Error(object sender, ErrorEventArgs e)
	{
		((DispatcherObject)this).Dispatcher.Invoke((Action)delegate
		{
			LogMessage("Output file watcher error: " + e.GetException().Message);
		});
	}

	private void ProcessImage(string imagePath)
	{
		try
		{
			string value = Path.GetExtension(imagePath).ToLower();
			string[] source = new string[5] { ".jpg", ".jpeg", ".png", ".bmp", ".gif" };
			if (!source.Contains(value))
			{
				LogMessage("Skipping unsupported file type: " + Path.GetFileName(imagePath));
			}
			else
			{
				if (_processedFiles.Contains(imagePath))
				{
					return;
				}
				Thread.Sleep(500);
				if (!File.Exists(imagePath))
				{
					LogMessage("File no longer exists: " + Path.GetFileName(imagePath));
					return;
				}
				int num = 10;
				int num2 = 0;
				long num3 = 0L;
				while (num2 < num)
				{
					try
					{
						FileInfo fileInfo = new FileInfo(imagePath);
						long length = fileInfo.Length;
						if (length == num3 && length > 0)
						{
							break;
						}
						num3 = length;
						Thread.Sleep(300);
						num2++;
						continue;
					}
					catch
					{
						Thread.Sleep(300);
						num2++;
						continue;
					}
				}
				LogMessage("Processing image: " + Path.GetFileName(imagePath));
				if (_compositorService == null)
				{
					return;
				}
				LoadInputFolderImages();
				if (_imageCountMode == 1)
				{
					int positionX = (int)PositionXSlider.Value;
					int positionY = (int)PositionYSlider.Value;
					float scale = (float)ScaleSlider.Value;
					(int effectiveFixedWidth, int effectiveFixedHeight, float effectiveScale) tuple = CalculateEffectiveSize(_fixedImageWidth, _fixedImageHeight, scale);
					int item = tuple.effectiveFixedWidth;
					int item2 = tuple.effectiveFixedHeight;
					float item3 = tuple.effectiveScale;
					(int widthPixels, int heightPixels) paperSizePixelsForLayout = GetPaperSizePixelsForLayout(_selectedLayout);
					int item4 = paperSizePixelsForLayout.widthPixels;
					int item5 = paperSizePixelsForLayout.heightPixels;
					string text = _compositorService.CompositeImage(imagePath, positionX, positionY, item3, item, item2, _isGrayscaleEnabled, item4, item5);
					if (!string.IsNullOrEmpty(text) && File.Exists(text))
					{
						LogMessage("Generated output: " + Path.GetFileName(text));
						_processedFiles.Add(imagePath);
						_currentInputImagePath = imagePath;
						LoadPreviewImage(OutputPreview, text);
					}
				}
				else if (_imageCountMode == 2)
				{
					int num4 = _inputFolderImages.IndexOf(imagePath);
					if (num4 < 0)
					{
						LogMessage("New image not found in folder list: " + Path.GetFileName(imagePath));
						return;
					}
					string text2 = null;
					for (int num5 = num4 - 1; num5 >= 0; num5--)
					{
						if (!_processedFiles.Contains(_inputFolderImages[num5]))
						{
							text2 = _inputFolderImages[num5];
							break;
						}
					}
					if (text2 != null && File.Exists(text2))
					{
						List<(string, int, int, float, int, int, bool)> list = new List<(string, int, int, float, int, int, bool)>();
						int item6 = (int)PositionXSlider.Value;
						int item7 = (int)PositionYSlider.Value;
						float scale2 = (float)ScaleSlider.Value;
						var (item8, item9, item10) = CalculateEffectiveSize(_fixedImageWidth, _fixedImageHeight, scale2);
						list.Add((text2, item6, item7, item10, item8, item9, _isGrayscaleEnabled));
						int item11 = (int)SecondImagePositionXSlider.Value;
						int item12 = (int)SecondImagePositionYSlider.Value;
						float scale3 = (float)SecondImageScaleSlider.Value;
						var (item13, item14, item15) = CalculateEffectiveSize(_fixedSecondImageWidth, _fixedSecondImageHeight, scale3);
						list.Add((imagePath, item11, item12, item15, item13, item14, _isSecondImageGrayscaleEnabled));
						string layout = ((!string.IsNullOrWhiteSpace(_autoPrintLayout)) ? _autoPrintLayout : _selectedLayout);
						(int widthPixels, int heightPixels) paperSizePixelsForLayout2 = GetPaperSizePixelsForLayout(layout);
						int item16 = paperSizePixelsForLayout2.widthPixels;
						int item17 = paperSizePixelsForLayout2.heightPixels;
						string text3 = _compositorService.CompositeMultipleImages(list, item16, item17);
						if (string.IsNullOrEmpty(text3) || !File.Exists(text3))
						{
							return;
						}
						LogMessage("Generated output: " + Path.GetFileName(text3));
						_processedFiles.Add(text2);
						_processedFiles.Add(imagePath);
						LoadPreviewImage(OutputPreview, text3);
						int currentImageIndex = _currentImageIndex;
						LoadInputFolderImages();
						int num6 = _inputFolderImages.IndexOf(text2);
						if (num6 >= 0)
						{
							if ((currentImageIndex >= 0 && currentImageIndex < _inputFolderImages.Count && currentImageIndex + 1 >= _inputFolderImages.Count) || currentImageIndex == num6 || currentImageIndex == num6)
							{
								_currentImageIndex = num6;
								LoadAndDisplayMultipleImages();
							}
							else if (currentImageIndex >= 0 && currentImageIndex < _inputFolderImages.Count)
							{
								_currentImageIndex = currentImageIndex;
								LoadAndDisplayMultipleImages();
							}
						}
					}
					else
					{
						LogMessage("Waiting for more images to form a pair with: " + Path.GetFileName(imagePath));
					}
				}
				else
				{
					if (_imageCountMode != 3)
					{
						return;
					}
					int num7 = _inputFolderImages.IndexOf(imagePath);
					if (num7 < 0)
					{
						LogMessage("New image not found in folder list: " + Path.GetFileName(imagePath));
						return;
					}
					List<string> list2 = new List<string>();
					int num8 = num7 - 1;
					while (num8 >= 0 && list2.Count < 2)
					{
						if (!_processedFiles.Contains(_inputFolderImages[num8]))
						{
							list2.Insert(0, _inputFolderImages[num8]);
						}
						num8--;
					}
					if (list2.Count == 2 && list2.All(File.Exists))
					{
						List<(string, int, int, float, int, int, bool)> list3 = new List<(string, int, int, float, int, int, bool)>();
						int item18 = (int)PositionXSlider.Value;
						int item19 = (int)PositionYSlider.Value;
						float scale4 = (float)ScaleSlider.Value;
						var (item20, item21, item22) = CalculateEffectiveSize(_fixedImageWidth, _fixedImageHeight, scale4);
						list3.Add((list2[0], item18, item19, item22, item20, item21, _isGrayscaleEnabled));
						int item23 = (int)SecondImagePositionXSlider.Value;
						int item24 = (int)SecondImagePositionYSlider.Value;
						float scale5 = (float)SecondImageScaleSlider.Value;
						var (item25, item26, item27) = CalculateEffectiveSize(_fixedSecondImageWidth, _fixedSecondImageHeight, scale5);
						list3.Add((list2[1], item23, item24, item27, item25, item26, _isSecondImageGrayscaleEnabled));
						int item28 = (int)ThirdImagePositionXSlider.Value;
						int item29 = (int)ThirdImagePositionYSlider.Value;
						float scale6 = (float)ThirdImageScaleSlider.Value;
						var (item30, item31, item32) = CalculateEffectiveSize(_fixedThirdImageWidth, _fixedThirdImageHeight, scale6);
						list3.Add((imagePath, item28, item29, item32, item30, item31, _isThirdImageGrayscaleEnabled));
						string layout2 = ((!string.IsNullOrWhiteSpace(_autoPrintLayout)) ? _autoPrintLayout : _selectedLayout);
						(int widthPixels, int heightPixels) paperSizePixelsForLayout3 = GetPaperSizePixelsForLayout(layout2);
						int item33 = paperSizePixelsForLayout3.widthPixels;
						int item34 = paperSizePixelsForLayout3.heightPixels;
						string text4 = _compositorService.CompositeMultipleImages(list3, item33, item34);
						if (string.IsNullOrEmpty(text4) || !File.Exists(text4))
						{
							return;
						}
						LogMessage("Generated output: " + Path.GetFileName(text4));
						_processedFiles.Add(list2[0]);
						_processedFiles.Add(list2[1]);
						_processedFiles.Add(imagePath);
						LoadPreviewImage(OutputPreview, text4);
						int currentImageIndex2 = _currentImageIndex;
						LoadInputFolderImages();
						int num9 = _inputFolderImages.IndexOf(list2[0]);
						if (num9 >= 0)
						{
							if ((currentImageIndex2 >= 0 && currentImageIndex2 < _inputFolderImages.Count && (currentImageIndex2 + 1 >= _inputFolderImages.Count || currentImageIndex2 + 2 >= _inputFolderImages.Count)) || currentImageIndex2 == num9 || currentImageIndex2 == num9)
							{
								_currentImageIndex = num9;
								LoadAndDisplayMultipleImages();
							}
							else if (currentImageIndex2 >= 0 && currentImageIndex2 < _inputFolderImages.Count)
							{
								_currentImageIndex = currentImageIndex2;
								LoadAndDisplayMultipleImages();
							}
						}
					}
					else
					{
						LogMessage("Waiting for more images to form a triplet with: " + Path.GetFileName(imagePath));
					}
				}
			}
		}
		catch (Exception ex)
		{
			LogMessage("Error processing image: " + ex.Message);
		}
	}

	private void LoadPreviewImage(System.Windows.Controls.Image imageControl, string imagePath)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if (!File.Exists(imagePath))
			{
				return;
			}
			using Bitmap bitmap = new Bitmap(imagePath);
			nint hbitmap = bitmap.GetHbitmap();
			try
			{
				BitmapSource source = Imaging.CreateBitmapSourceFromHBitmap(hbitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
				imageControl.Source = source;
			}
			finally
			{
				NativeMethods.DeleteObject(hbitmap);
			}
		}
		catch (Exception ex)
		{
			LogMessage("Error loading preview: " + ex.Message);
		}
	}

	private void PositionScale_Changed(object sender, RoutedEventArgs e)
	{
		if (_updatingControls || !_isInitialized)
		{
			return;
		}
		if (sender == ScaleSlider)
		{
			float num = (float)ScaleSlider.Value;
			int num2;
			int num3;
			int num4;
			int num5;
			if (_fixedImageWidth > 0 && _fixedImageHeight > 0)
			{
				num2 = (int)((float)_fixedImageWidth * (_previousImageScale / 100f));
				num3 = (int)((float)_fixedImageHeight * (_previousImageScale / 100f));
				num4 = (int)((float)_fixedImageWidth * (num / 100f));
				num5 = (int)((float)_fixedImageHeight * (num / 100f));
			}
			else
			{
				if (_originalImageWidth <= 0 || _originalImageHeight <= 0)
				{
					_previousImageScale = num;
					PositionXTextBox.Text = ((int)PositionXSlider.Value).ToString();
					PositionYTextBox.Text = ((int)PositionYSlider.Value).ToString();
					ScaleTextBox.Text = ((int)ScaleSlider.Value).ToString();
					UpdateImageDimensionsDisplay();
					return;
				}
				num2 = (int)((float)_originalImageWidth * (_previousImageScale / 100f));
				num3 = (int)((float)_originalImageHeight * (_previousImageScale / 100f));
				num4 = (int)((float)_originalImageWidth * (num / 100f));
				num5 = (int)((float)_originalImageHeight * (num / 100f));
			}
			int num6 = num2 - num4;
			int num7 = num3 - num5;
			int num8 = (int)PositionXSlider.Value;
			int num9 = (int)PositionYSlider.Value;
			_updatingControls = true;
			PositionXSlider.Value = num8 - num6 / 2;
			PositionYSlider.Value = num9 - num7 / 2;
			_updatingControls = false;
			_previousImageScale = num;
		}
		PositionXTextBox.Text = ((int)PositionXSlider.Value).ToString();
		PositionYTextBox.Text = ((int)PositionYSlider.Value).ToString();
		ScaleTextBox.Text = ((int)ScaleSlider.Value).ToString();
		UpdateImageDimensionsDisplay();
		if (_previewUpdateTimer != null)
		{
			_previewUpdateTimer.Stop();
			_previewUpdateTimer.Start();
		}
	}

	private void PositionXTextBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (!_updatingControls && int.TryParse(PositionXTextBox.Text, out var result))
		{
			result = Math.Max(-999, Math.Min(999, result));
			_updatingControls = true;
			PositionXSlider.Value = result;
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void PositionYTextBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (!_updatingControls && int.TryParse(PositionYTextBox.Text, out var result))
		{
			result = Math.Max(-999, Math.Min(999, result));
			_updatingControls = true;
			PositionYSlider.Value = result;
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void ScaleTextBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (_updatingControls || !float.TryParse(ScaleTextBox.Text, out var result))
		{
			return;
		}
		result = Math.Max(1f, Math.Min(2000f, result));
		float num = (float)ScaleSlider.Value;
		int num2;
		int num3;
		int num4;
		int num5;
		if (_fixedImageWidth > 0 && _fixedImageHeight > 0)
		{
			num2 = (int)((float)_fixedImageWidth * (num / 100f));
			num3 = (int)((float)_fixedImageHeight * (num / 100f));
			num4 = (int)((float)_fixedImageWidth * (result / 100f));
			num5 = (int)((float)_fixedImageHeight * (result / 100f));
		}
		else
		{
			if (_originalImageWidth <= 0 || _originalImageHeight <= 0)
			{
				_updatingControls = true;
				ScaleSlider.Value = result;
				_updatingControls = false;
				UpdateImageDimensionsDisplay();
				return;
			}
			num2 = (int)((float)_originalImageWidth * (num / 100f));
			num3 = (int)((float)_originalImageHeight * (num / 100f));
			num4 = (int)((float)_originalImageWidth * (result / 100f));
			num5 = (int)((float)_originalImageHeight * (result / 100f));
		}
		int num6 = num2 - num4;
		int num7 = num3 - num5;
		int num8 = (int)PositionXSlider.Value;
		int num9 = (int)PositionYSlider.Value;
		_updatingControls = true;
		ScaleSlider.Value = result;
		PositionXSlider.Value = num8 - num6 / 2;
		PositionYSlider.Value = num9 - num7 / 2;
		PositionXTextBox.Text = ((int)PositionXSlider.Value).ToString();
		PositionYTextBox.Text = ((int)PositionYSlider.Value).ToString();
		_previousImageScale = result;
		_updatingControls = false;
		UpdateImageDimensionsDisplay();
		if (_previewUpdateTimer != null)
		{
			_previewUpdateTimer.Stop();
			_previewUpdateTimer.Start();
		}
	}

	private void ScaleQuickButton_Click(object sender, RoutedEventArgs e)
	{
		if (!(sender is System.Windows.Controls.Button { Tag: string tag }) || !float.TryParse(tag, out var result))
		{
			return;
		}
		float num = (float)ScaleSlider.Value;
		int num2;
		int num3;
		int num4;
		int num5;
		if (_fixedImageWidth > 0 && _fixedImageHeight > 0)
		{
			num2 = (int)((float)_fixedImageWidth * (num / 100f));
			num3 = (int)((float)_fixedImageHeight * (num / 100f));
			num4 = (int)((float)_fixedImageWidth * (result / 100f));
			num5 = (int)((float)_fixedImageHeight * (result / 100f));
		}
		else
		{
			if (_originalImageWidth <= 0 || _originalImageHeight <= 0)
			{
				_updatingControls = true;
				ScaleSlider.Value = result;
				ScaleTextBox.Text = result.ToString("0");
				_updatingControls = false;
				UpdateImageDimensionsDisplay();
				return;
			}
			num2 = (int)((float)_originalImageWidth * (num / 100f));
			num3 = (int)((float)_originalImageHeight * (num / 100f));
			num4 = (int)((float)_originalImageWidth * (result / 100f));
			num5 = (int)((float)_originalImageHeight * (result / 100f));
		}
		int num6 = num2 - num4;
		int num7 = num3 - num5;
		int num8 = (int)PositionXSlider.Value;
		int num9 = (int)PositionYSlider.Value;
		_updatingControls = true;
		ScaleSlider.Value = result;
		ScaleTextBox.Text = result.ToString("0");
		PositionXSlider.Value = num8 - num6 / 2;
		PositionYSlider.Value = num9 - num7 / 2;
		PositionXTextBox.Text = ((int)PositionXSlider.Value).ToString();
		PositionYTextBox.Text = ((int)PositionYSlider.Value).ToString();
		_previousImageScale = result;
		_updatingControls = false;
		UpdateImageDimensionsDisplay();
		if (_previewUpdateTimer != null)
		{
			_previewUpdateTimer.Stop();
			_previewUpdateTimer.Start();
		}
	}

	private void ResetPositionScale_Click(object sender, RoutedEventArgs e)
	{
		_updatingControls = true;
		PositionXSlider.Value = 0.0;
		PositionYSlider.Value = 0.0;
		ScaleSlider.Value = 100.0;
		PositionXTextBox.Text = "0";
		PositionYTextBox.Text = "0";
		ScaleTextBox.Text = "100";
		_updatingControls = false;
		if (_previewUpdateTimer != null)
		{
			_previewUpdateTimer.Stop();
		}
		UpdatePreview();
	}

	private void LoadTestImage_Click(object sender, RoutedEventArgs e)
	{
		Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog
		{
			Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files (*.*)|*.*",
			Title = "Select Test Photo"
		};
		if (openFileDialog.ShowDialog() != true)
		{
			return;
		}
		try
		{
			_currentInputImagePath = openFileDialog.FileName;
			LogMessage("Test photo loaded: " + Path.GetFileName(openFileDialog.FileName));
			if (!string.IsNullOrEmpty(Layout1PathTextBox.Text) && File.Exists(Layout1PathTextBox.Text))
			{
				UpdatePreview();
			}
		}
		catch (Exception ex)
		{
			LogMessage("Error loading test photo: " + ex.Message);
		}
	}

	private void EditPhoto_Click(object sender, RoutedEventArgs e)
	{
		if (string.IsNullOrEmpty(_currentInputImagePath) || !File.Exists(_currentInputImagePath))
		{
			System.Windows.MessageBox.Show("Please load a photo first.", "No Photo", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
		string text = Path.Combine(baseDirectory, "Editor", "Editor.exe");
		if (!File.Exists(text))
		{
			System.Windows.MessageBox.Show("Editor not found at: " + text, "Editor Not Found", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		try
		{
			Process.Start(new ProcessStartInfo
			{
				FileName = text,
				Arguments = "\"" + _currentInputImagePath + "\"",
				UseShellExecute = false,
				WorkingDirectory = Path.GetDirectoryName(text)
			});
		}
		catch (Exception ex)
		{
			System.Windows.MessageBox.Show("Error launching editor: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
		}
	}

	private void UpdatePreview_Click(object sender, RoutedEventArgs e)
	{
		UpdatePreview();
		if (!string.IsNullOrWhiteSpace(InputFolderTextBox.Text) && Directory.Exists(InputFolderTextBox.Text) && !string.IsNullOrWhiteSpace(OutputFolderTextBox.Text) && Directory.Exists(OutputFolderTextBox.Text) && !string.IsNullOrWhiteSpace(Layout1PathTextBox.Text) && File.Exists(Layout1PathTextBox.Text))
		{
			ProcessAllImagesInFolder();
		}
	}

	private void NextImage_Click(object sender, RoutedEventArgs e)
	{
		if (_useInternalPrintFormat && string.IsNullOrWhiteSpace(_selectedLayout))
		{
			System.Windows.MessageBox.Show("Please select the page layout format first !!!", "No Layout Selected", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
		else
		{
			if (_inputFolderImages.Count == 0)
			{
				return;
			}
			if (_imageCountMode == 1)
			{
				_currentImageIndex++;
				if (_currentImageIndex >= _inputFolderImages.Count)
				{
					_currentImageIndex = 0;
				}
				LoadAndDisplayImage(_inputFolderImages[_currentImageIndex]);
			}
			else if (_imageCountMode == 2)
			{
				int num = _currentImageIndex + 2;
				if (num < _inputFolderImages.Count)
				{
					_currentImageIndex = num;
					LoadAndDisplayMultipleImages();
				}
				UpdateNavigationButtons();
			}
			else if (_imageCountMode == 3)
			{
				int num2 = _currentImageIndex + 3;
				if (num2 < _inputFolderImages.Count)
				{
					_currentImageIndex = num2;
					LoadAndDisplayMultipleImages();
				}
				UpdateNavigationButtons();
			}
		}
	}

	private void PreviousImage_Click(object sender, RoutedEventArgs e)
	{
		if (_useInternalPrintFormat && string.IsNullOrWhiteSpace(_selectedLayout))
		{
			System.Windows.MessageBox.Show("Please select the page layout format first !!!", "No Layout Selected", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
		else
		{
			if (_inputFolderImages.Count == 0)
			{
				return;
			}
			if (_imageCountMode == 1)
			{
				_currentImageIndex--;
				if (_currentImageIndex < 0)
				{
					_currentImageIndex = _inputFolderImages.Count - 1;
				}
				LoadAndDisplayImage(_inputFolderImages[_currentImageIndex]);
			}
			else if (_imageCountMode == 2)
			{
				int num = _currentImageIndex - 2;
				if (num >= 0)
				{
					_currentImageIndex = num;
					LoadAndDisplayMultipleImages();
				}
				UpdateNavigationButtons();
			}
			else if (_imageCountMode == 3)
			{
				int num2 = _currentImageIndex - 3;
				if (num2 >= 0)
				{
					_currentImageIndex = num2;
					LoadAndDisplayMultipleImages();
				}
				UpdateNavigationButtons();
			}
		}
	}

	private void LoadAndDisplayMultipleImages()
	{
		if (_inputFolderImages.Count == 0)
		{
			return;
		}
		if (_currentImageIndex < _inputFolderImages.Count)
		{
			_currentInputImagePath = _inputFolderImages[_currentImageIndex];
			LoadImageDimensions(_currentInputImagePath, ref _originalImageWidth, ref _originalImageHeight);
			if (_fixedImageWidth > 0 && _fixedImageHeight > 0)
			{
				_previousImageWidth = _fixedImageWidth;
				_previousImageHeight = _fixedImageHeight;
			}
			else
			{
				_previousImageWidth = _originalImageWidth;
				_previousImageHeight = _originalImageHeight;
			}
			_previousImageScale = (float)ScaleSlider.Value;
		}
		else
		{
			_currentInputImagePath = null;
			_originalImageWidth = 0;
			_originalImageHeight = 0;
		}
		if (_imageCountMode >= 2)
		{
			int num = _currentImageIndex + 1;
			if (num < _inputFolderImages.Count)
			{
				_currentSecondImagePath = _inputFolderImages[num];
				LoadImageDimensions(_currentSecondImagePath, ref _originalSecondImageWidth, ref _originalSecondImageHeight);
				if (_fixedSecondImageWidth > 0 && _fixedSecondImageHeight > 0)
				{
					_previousSecondImageWidth = _fixedSecondImageWidth;
					_previousSecondImageHeight = _fixedSecondImageHeight;
				}
				else
				{
					_previousSecondImageWidth = _originalSecondImageWidth;
					_previousSecondImageHeight = _originalSecondImageHeight;
				}
				_previousSecondImageScale = (float)SecondImageScaleSlider.Value;
			}
			else
			{
				_currentSecondImagePath = null;
				_originalSecondImageWidth = 0;
				_originalSecondImageHeight = 0;
			}
		}
		else
		{
			_currentSecondImagePath = null;
			_originalSecondImageWidth = 0;
			_originalSecondImageHeight = 0;
		}
		if (_imageCountMode == 3)
		{
			int num2 = _currentImageIndex + 2;
			if (num2 < _inputFolderImages.Count)
			{
				_currentThirdImagePath = _inputFolderImages[num2];
				LoadImageDimensions(_currentThirdImagePath, ref _originalThirdImageWidth, ref _originalThirdImageHeight);
				if (_fixedThirdImageWidth > 0 && _fixedThirdImageHeight > 0)
				{
					_previousThirdImageWidth = _fixedThirdImageWidth;
					_previousThirdImageHeight = _fixedThirdImageHeight;
				}
				else
				{
					_previousThirdImageWidth = _originalThirdImageWidth;
					_previousThirdImageHeight = _originalThirdImageHeight;
				}
				_previousThirdImageScale = (float)ThirdImageScaleSlider.Value;
			}
			else
			{
				_currentThirdImagePath = null;
				_originalThirdImageWidth = 0;
				_originalThirdImageHeight = 0;
			}
		}
		else
		{
			_currentThirdImagePath = null;
			_originalThirdImageWidth = 0;
			_originalThirdImageHeight = 0;
		}
		UpdateImageDimensionsDisplay();
		UpdateNavigationButtons();
		if (!string.IsNullOrEmpty(Layout1PathTextBox.Text) && File.Exists(Layout1PathTextBox.Text))
		{
			UpdatePreview();
		}
	}

	private void UpdateNavigationButtons()
	{
		if (NextImageButton != null && PreviousImageButton != null)
		{
			if (_inputFolderImages.Count == 0)
			{
				NextImageButton.IsEnabled = false;
				PreviousImageButton.IsEnabled = false;
			}
			else if (_imageCountMode == 1)
			{
				NextImageButton.IsEnabled = true;
				PreviousImageButton.IsEnabled = true;
			}
			else if (_imageCountMode == 2)
			{
				int num = _currentImageIndex + 2;
				bool isEnabled = num < _inputFolderImages.Count;
				NextImageButton.IsEnabled = isEnabled;
				bool isEnabled2 = _currentImageIndex > 0;
				PreviousImageButton.IsEnabled = isEnabled2;
			}
			else if (_imageCountMode == 3)
			{
				int num2 = _currentImageIndex + 3;
				bool isEnabled3 = num2 < _inputFolderImages.Count;
				NextImageButton.IsEnabled = isEnabled3;
				bool isEnabled4 = _currentImageIndex > 0;
				PreviousImageButton.IsEnabled = isEnabled4;
			}
		}
	}

	private void SetImageSize_Click(object sender, RoutedEventArgs e)
	{
		if (int.TryParse(ImageWidthTextBox.Text, out var result) && int.TryParse(ImageHeightTextBox.Text, out var result2))
		{
			if (result > 0 && result2 > 0)
			{
				float num = (float)ScaleSlider.Value;
				int num2;
				int num3;
				if (_fixedImageWidth > 0 && _fixedImageHeight > 0)
				{
					num2 = (int)((float)_fixedImageWidth * (num / 100f));
					num3 = (int)((float)_fixedImageHeight * (num / 100f));
				}
				else if (_originalImageWidth > 0 && _originalImageHeight > 0)
				{
					num2 = (int)((float)_originalImageWidth * (num / 100f));
					num3 = (int)((float)_originalImageHeight * (num / 100f));
				}
				else
				{
					num2 = result;
					num3 = result2;
				}
				int num4 = num2 - result;
				int num5 = num3 - result2;
				int num6 = (int)PositionXSlider.Value;
				int num7 = (int)PositionYSlider.Value;
				_previousImageWidth = _fixedImageWidth;
				_previousImageHeight = _fixedImageHeight;
				_fixedImageWidth = result;
				_fixedImageHeight = result2;
				_updatingControls = true;
				ScaleSlider.Value = 100.0;
				ScaleTextBox.Text = "100";
				PositionXSlider.Value = num6 - num4 / 2;
				PositionYSlider.Value = num7 - num5 / 2;
				PositionXTextBox.Text = ((int)PositionXSlider.Value).ToString();
				PositionYTextBox.Text = ((int)PositionYSlider.Value).ToString();
				_previousImageScale = 100f;
				_updatingControls = false;
				if (!string.IsNullOrEmpty(_currentInputImagePath) && File.Exists(_currentInputImagePath))
				{
					UpdatePreview();
					UpdateImageDimensionsDisplay();
				}
			}
			else
			{
				System.Windows.MessageBox.Show("Width and height must be greater than 0.", "Invalid Size", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			}
		}
		else
		{
			System.Windows.MessageBox.Show("Please enter valid numeric values for width and height.", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
	}

	private void ApplyFirstImageSizeFromTextBoxes()
	{
		if (!_updatingControls && _isInitialized && int.TryParse(ImageWidthTextBox.Text, out var result) && int.TryParse(ImageHeightTextBox.Text, out var result2) && result > 0 && result2 > 0)
		{
			float num = (float)ScaleSlider.Value;
			int num2;
			int num3;
			if (_fixedImageWidth > 0 && _fixedImageHeight > 0)
			{
				num2 = (int)((float)_fixedImageWidth * (num / 100f));
				num3 = (int)((float)_fixedImageHeight * (num / 100f));
			}
			else if (_originalImageWidth > 0 && _originalImageHeight > 0)
			{
				num2 = (int)((float)_originalImageWidth * (num / 100f));
				num3 = (int)((float)_originalImageHeight * (num / 100f));
			}
			else
			{
				num2 = result;
				num3 = result2;
			}
			int num4 = num2 - result;
			int num5 = num3 - result2;
			int num6 = (int)PositionXSlider.Value;
			int num7 = (int)PositionYSlider.Value;
			_previousImageWidth = _fixedImageWidth;
			_previousImageHeight = _fixedImageHeight;
			_fixedImageWidth = result;
			_fixedImageHeight = result2;
			_updatingControls = true;
			ScaleSlider.Value = 100.0;
			ScaleTextBox.Text = "100";
			PositionXSlider.Value = num6 - num4 / 2;
			PositionYSlider.Value = num7 - num5 / 2;
			PositionXTextBox.Text = ((int)PositionXSlider.Value).ToString();
			PositionYTextBox.Text = ((int)PositionYSlider.Value).ToString();
			_previousImageScale = 100f;
			_updatingControls = false;
			if (!string.IsNullOrEmpty(_currentInputImagePath) && File.Exists(_currentInputImagePath))
			{
				UpdatePreview();
				UpdateImageDimensionsDisplay();
			}
		}
	}

	private void ApplySecondImageSizeFromTextBoxes()
	{
		if (!_updatingControls && _isInitialized && int.TryParse(SecondImageWidthTextBox.Text, out var result) && int.TryParse(SecondImageHeightTextBox.Text, out var result2) && result > 0 && result2 > 0)
		{
			int num2;
			int num3;
			if (_previousSecondImageWidth > 0 && _previousSecondImageHeight > 0)
			{
				float num = (float)SecondImageScaleSlider.Value;
				num2 = (int)((float)_previousSecondImageWidth * (num / 100f));
				num3 = (int)((float)_previousSecondImageHeight * (num / 100f));
			}
			else if (_fixedSecondImageWidth > 0 && _fixedSecondImageHeight > 0)
			{
				float num4 = (float)SecondImageScaleSlider.Value;
				num2 = (int)((float)_fixedSecondImageWidth * (num4 / 100f));
				num3 = (int)((float)_fixedSecondImageHeight * (num4 / 100f));
			}
			else if (_originalSecondImageWidth > 0 && _originalSecondImageHeight > 0)
			{
				float num5 = (float)SecondImageScaleSlider.Value;
				num2 = (int)((float)_originalSecondImageWidth * (num5 / 100f));
				num3 = (int)((float)_originalSecondImageHeight * (num5 / 100f));
			}
			else
			{
				num2 = result;
				num3 = result2;
			}
			int num6 = num2 - result;
			int num7 = num3 - result2;
			int num8 = (int)SecondImagePositionXSlider.Value;
			int num9 = (int)SecondImagePositionYSlider.Value;
			_previousSecondImageWidth = _fixedSecondImageWidth;
			_previousSecondImageHeight = _fixedSecondImageHeight;
			_fixedSecondImageWidth = result;
			_fixedSecondImageHeight = result2;
			_updatingControls = true;
			SecondImageScaleSlider.Value = 100.0;
			SecondImageScaleTextBox.Text = "100";
			SecondImagePositionXSlider.Value = num8 - num6 / 2;
			SecondImagePositionYSlider.Value = num9 - num7 / 2;
			SecondImagePositionXTextBox.Text = ((int)SecondImagePositionXSlider.Value).ToString();
			SecondImagePositionYTextBox.Text = ((int)SecondImagePositionYSlider.Value).ToString();
			_previousSecondImageScale = 100f;
			_updatingControls = false;
			if ((!string.IsNullOrEmpty(_currentInputImagePath) && File.Exists(_currentInputImagePath)) || (!string.IsNullOrEmpty(_currentSecondImagePath) && File.Exists(_currentSecondImagePath)))
			{
				UpdatePreview();
				UpdateImageDimensionsDisplay();
			}
		}
	}

	private void ApplyThirdImageSizeFromTextBoxes()
	{
		if (!_updatingControls && _isInitialized && int.TryParse(ThirdImageWidthTextBox.Text, out var result) && int.TryParse(ThirdImageHeightTextBox.Text, out var result2) && result > 0 && result2 > 0)
		{
			float num = (float)ThirdImageScaleSlider.Value;
			int num2;
			int num3;
			if (_fixedThirdImageWidth > 0 && _fixedThirdImageHeight > 0)
			{
				num2 = (int)((float)_fixedThirdImageWidth * (num / 100f));
				num3 = (int)((float)_fixedThirdImageHeight * (num / 100f));
			}
			else if (_originalThirdImageWidth > 0 && _originalThirdImageHeight > 0)
			{
				num2 = (int)((float)_originalThirdImageWidth * (num / 100f));
				num3 = (int)((float)_originalThirdImageHeight * (num / 100f));
			}
			else
			{
				num2 = result;
				num3 = result2;
			}
			int num4 = num2 - result;
			int num5 = num3 - result2;
			int num6 = (int)ThirdImagePositionXSlider.Value;
			int num7 = (int)ThirdImagePositionYSlider.Value;
			_previousThirdImageWidth = _fixedThirdImageWidth;
			_previousThirdImageHeight = _fixedThirdImageHeight;
			_fixedThirdImageWidth = result;
			_fixedThirdImageHeight = result2;
			_updatingControls = true;
			ThirdImageScaleSlider.Value = 100.0;
			ThirdImageScaleTextBox.Text = "100";
			ThirdImagePositionXSlider.Value = num6 - num4 / 2;
			ThirdImagePositionYSlider.Value = num7 - num5 / 2;
			ThirdImagePositionXTextBox.Text = ((int)ThirdImagePositionXSlider.Value).ToString();
			ThirdImagePositionYTextBox.Text = ((int)ThirdImagePositionYSlider.Value).ToString();
			_previousThirdImageScale = 100f;
			_updatingControls = false;
			if ((!string.IsNullOrEmpty(_currentInputImagePath) && File.Exists(_currentInputImagePath)) || (!string.IsNullOrEmpty(_currentSecondImagePath) && File.Exists(_currentSecondImagePath)) || (!string.IsNullOrEmpty(_currentThirdImagePath) && File.Exists(_currentThirdImagePath)))
			{
				UpdatePreview();
				UpdateImageDimensionsDisplay();
			}
		}
	}

	private void ImageWidthUp_Click(object sender, RoutedEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		if (int.TryParse(ImageWidthTextBox.Text, out var result))
		{
			int num2 = result + num;
			if (num2 > 0)
			{
				ImageWidthTextBox.Text = num2.ToString();
				if (_previewUpdateTimer != null)
				{
					_previewUpdateTimer.Stop();
					_previewUpdateTimer.Start();
				}
			}
		}
		else
		{
			ImageWidthTextBox.Text = "1";
		}
	}

	private void ImageWidthDown_Click(object sender, RoutedEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		if (int.TryParse(ImageWidthTextBox.Text, out var result))
		{
			int num2 = result - num;
			if (num2 > 0)
			{
				ImageWidthTextBox.Text = num2.ToString();
				if (_previewUpdateTimer != null)
				{
					_previewUpdateTimer.Stop();
					_previewUpdateTimer.Start();
				}
			}
		}
		else
		{
			ImageWidthTextBox.Text = "1";
		}
	}

	private void ImageHeightUp_Click(object sender, RoutedEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		if (int.TryParse(ImageHeightTextBox.Text, out var result))
		{
			int num2 = result + num;
			if (num2 > 0)
			{
				ImageHeightTextBox.Text = num2.ToString();
				if (_previewUpdateTimer != null)
				{
					_previewUpdateTimer.Stop();
					_previewUpdateTimer.Start();
				}
			}
		}
		else
		{
			ImageHeightTextBox.Text = "1";
		}
	}

	private void ImageHeightDown_Click(object sender, RoutedEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		if (int.TryParse(ImageHeightTextBox.Text, out var result))
		{
			int num2 = result - num;
			if (num2 > 0)
			{
				ImageHeightTextBox.Text = num2.ToString();
				if (_previewUpdateTimer != null)
				{
					_previewUpdateTimer.Stop();
					_previewUpdateTimer.Start();
				}
			}
		}
		else
		{
			ImageHeightTextBox.Text = "1";
		}
	}

	private void GrayscaleButton_Click(object sender, RoutedEventArgs e)
	{
		if (sender is System.Windows.Controls.Button button)
		{
			bool flag = !_isGrayscaleEnabled;
			if (_imageCountMode == 1)
			{
				_isGrayscaleEnabled = flag;
			}
			else if (_imageCountMode == 2)
			{
				_isGrayscaleEnabled = flag;
				_isSecondImageGrayscaleEnabled = flag;
			}
			else if (_imageCountMode == 3)
			{
				_isGrayscaleEnabled = flag;
				_isSecondImageGrayscaleEnabled = flag;
				_isThirdImageGrayscaleEnabled = flag;
			}
			if (_isGrayscaleEnabled)
			{
				button.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(173, 216, 230));
			}
			else
			{
				button.Background = new SolidColorBrush(Colors.White);
			}
			if (!string.IsNullOrEmpty(_currentInputImagePath) && File.Exists(_currentInputImagePath) && !string.IsNullOrEmpty(Layout1PathTextBox.Text) && File.Exists(Layout1PathTextBox.Text))
			{
				UpdatePreview();
			}
		}
	}

	private void LoadProfile_Click(object sender, RoutedEventArgs e)
	{
		string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
		string path = Path.Combine(baseDirectory, "profile");
		if (!Directory.Exists(path))
		{
			Directory.CreateDirectory(path);
		}
		string[] files = Directory.GetFiles(path, "*.json");
		Array.Sort(files);
		if (files.Length == 0)
		{
			System.Windows.MessageBox.Show("No profile files found in the profile folder.", "No Profiles", MessageBoxButton.OK, MessageBoxImage.Asterisk);
			return;
		}
		_profileFiles.Clear();
		_profileFiles.AddRange(files);
		if (ProfileContextMenu != null)
		{
			ProfileContextMenu.Items.Clear();
			string[] array = files;
			foreach (string text in array)
			{
				string fileName = Path.GetFileName(text);
				MenuItem menuItem = new MenuItem
				{
					Header = fileName,
					Tag = text,
					IsCheckable = true,
					IsChecked = string.Equals(text, _currentProfilePath, StringComparison.OrdinalIgnoreCase)
				};
				menuItem.Click += ProfileMenuItem_Click;
				ProfileContextMenu.Items.Add(menuItem);
			}
			if (sender is System.Windows.Controls.Button placementTarget)
			{
				ProfileContextMenu.PlacementTarget = placementTarget;
				ProfileContextMenu.Placement = PlacementMode.Bottom;
				ProfileContextMenu.IsOpen = true;
			}
		}
	}

	private void LoadProfileByIndex(int index)
	{
		string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
		string text = Path.Combine(baseDirectory, "profile");
		if (!Directory.Exists(text))
		{
			LogMessage("Profile folder not found: " + text);
			return;
		}
		string[] files = Directory.GetFiles(text, "*.json");
		Array.Sort(files);
		_profileFiles.Clear();
		_profileFiles.AddRange(files);
		if (index < 0 || index >= _profileFiles.Count)
		{
			LogMessage($"Profile index {index + 1} is out of range. Available profiles: {_profileFiles.Count}");
		}
		else
		{
			string text2 = _profileFiles[index];
			LogMessage($"Loading profile {index + 1}: {Path.GetFileName(text2)}");
			LoadProfileFromFile(text2);
		}
	}

	private void ProfileMenuItem_Click(object sender, RoutedEventArgs e)
	{
		if (sender is MenuItem { Tag: string tag })
		{
			LoadProfileFromFile(tag);
		}
	}

	private void LoadProfileFromFile(string profileFilePath)
	{
		try
		{
			if (OutputPreview != null)
			{
				OutputPreview.Source = null;
			}
			_currentInputImagePath = null;
			_currentSecondImagePath = null;
			_currentThirdImagePath = null;
			_currentImageIndex = -1;
			ResetDashboardValues();
			_inputFolderImages.Clear();
			string json = File.ReadAllText(profileFilePath);
			ProfileData profileData = JsonSerializer.Deserialize<ProfileData>(json);
			if (profileData == null)
			{
				System.Windows.MessageBox.Show("Error: Failed to parse profile file.", "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
				return;
			}
			_currentProfilePath = profileFilePath;
			if (profileData.ImageCountMode >= 1 && profileData.ImageCountMode <= 3)
			{
				_imageCountMode = profileData.ImageCountMode;
				System.Windows.Controls.Button button = null;
				if (_imageCountMode == 1 && SingleImageButton != null)
				{
					button = SingleImageButton;
				}
				else if (_imageCountMode == 2 && TwoImageButton != null)
				{
					button = TwoImageButton;
				}
				else if (_imageCountMode == 3 && ThreeImageButton != null)
				{
					button = ThreeImageButton;
				}
				if (button != null)
				{
					if (_activeImageCountButton != null)
					{
						_activeImageCountButton.Background = new SolidColorBrush(Colors.White);
					}
					button.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(173, 216, 230));
					_activeImageCountButton = button;
					UpdateImageSectionVisibility();
				}
			}
			if (!string.IsNullOrEmpty(profileData.TemplateFilePath) && File.Exists(profileData.TemplateFilePath))
			{
				Layout1PathTextBox.Text = profileData.TemplateFilePath;
				LoadPreviewImage(OutputPreview, profileData.TemplateFilePath);
			}
			if (!string.IsNullOrEmpty(profileData.InputFolder))
			{
				InputFolderTextBox.Text = profileData.InputFolder;
				if (Directory.Exists(profileData.InputFolder))
				{
					SetupInputFolderWatcher(profileData.InputFolder);
					LoadInputFolderImages();
				}
			}
			if (!string.IsNullOrEmpty(profileData.OutputFolder))
			{
				OutputFolderTextBox.Text = profileData.OutputFolder;
				SaveOutputFolder(profileData.OutputFolder);
			}
			_updatingControls = true;
			try
			{
				if (profileData.Width > 0 && profileData.Height > 0)
				{
					ImageWidthTextBox.Text = profileData.Width.ToString();
					ImageHeightTextBox.Text = profileData.Height.ToString();
					_fixedImageWidth = profileData.Width;
					_fixedImageHeight = profileData.Height;
				}
				_isGrayscaleEnabled = profileData.IsGrayscaleEnabled;
				PositionXSlider.Value = profileData.PositionX;
				PositionYSlider.Value = profileData.PositionY;
				PositionXTextBox.Text = profileData.PositionX.ToString();
				PositionYTextBox.Text = profileData.PositionY.ToString();
				ScaleSlider.Value = profileData.Scale;
				ScaleTextBox.Text = profileData.Scale.ToString();
				_previousImageScale = profileData.Scale;
				if (profileData.PreviewZoomPercent > 0.0)
				{
					double val = profileData.PreviewZoomPercent / 100.0;
					val = Math.Max(0.1, Math.Min(10.0, val));
					_zoomLevel = val;
					UpdateZoom();
				}
				if (!string.IsNullOrWhiteSpace(profileData.PreviewBackgroundColor))
				{
					try
					{
						System.Windows.Media.Color color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(profileData.PreviewBackgroundColor);
						PreviewBorder.Background = new SolidColorBrush(color);
					}
					catch
					{
					}
				}
				_useInternalPrintFormat = profileData.UseInternalPrintFormat;
				if (UseInternalPrintFormatToggle != null)
				{
					UseInternalPrintFormatToggle.IsChecked = _useInternalPrintFormat;
				}
				if (!string.IsNullOrEmpty(profileData.SelectedLayout))
				{
					_selectedLayout = profileData.SelectedLayout.Trim();
					System.Windows.Controls.Button layoutButtonFromName = GetLayoutButtonFromName(profileData.SelectedLayout);
					if (_activeLayoutButton != null)
					{
						_activeLayoutButton.Background = new SolidColorBrush(Colors.White);
					}
					_activeLayoutButton = null;
					if (layoutButtonFromName != null)
					{
						layoutButtonFromName.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(173, 216, 230));
						_activeLayoutButton = layoutButtonFromName;
					}
					if (_previewUpdateTimer != null)
					{
						_previewUpdateTimer.Stop();
						_previewUpdateTimer.Start();
					}
				}
				if (profileData.SecondImageWidth > 0 && profileData.SecondImageHeight > 0)
				{
					SecondImageWidthTextBox.Text = profileData.SecondImageWidth.ToString();
					SecondImageHeightTextBox.Text = profileData.SecondImageHeight.ToString();
					_fixedSecondImageWidth = profileData.SecondImageWidth;
					_fixedSecondImageHeight = profileData.SecondImageHeight;
				}
				_isSecondImageGrayscaleEnabled = profileData.IsSecondImageGrayscaleEnabled;
				SecondImagePositionXSlider.Value = profileData.SecondImagePositionX;
				SecondImagePositionYSlider.Value = profileData.SecondImagePositionY;
				SecondImageScaleSlider.Value = profileData.SecondImageScale;
				SecondImagePositionXTextBox.Text = profileData.SecondImagePositionX.ToString();
				SecondImagePositionYTextBox.Text = profileData.SecondImagePositionY.ToString();
				SecondImageScaleTextBox.Text = profileData.SecondImageScale.ToString();
				if (profileData.ThirdImageWidth > 0 && profileData.ThirdImageHeight > 0)
				{
					ThirdImageWidthTextBox.Text = profileData.ThirdImageWidth.ToString();
					ThirdImageHeightTextBox.Text = profileData.ThirdImageHeight.ToString();
					_fixedThirdImageWidth = profileData.ThirdImageWidth;
					_fixedThirdImageHeight = profileData.ThirdImageHeight;
				}
				_isThirdImageGrayscaleEnabled = profileData.IsThirdImageGrayscaleEnabled;
				ThirdImagePositionXSlider.Value = profileData.ThirdImagePositionX;
				ThirdImagePositionYSlider.Value = profileData.ThirdImagePositionY;
				ThirdImageScaleSlider.Value = profileData.ThirdImageScale;
				ThirdImagePositionXTextBox.Text = profileData.ThirdImagePositionX.ToString();
				ThirdImagePositionYTextBox.Text = profileData.ThirdImagePositionY.ToString();
				ThirdImageScaleTextBox.Text = profileData.ThirdImageScale.ToString();
				_previousThirdImageScale = profileData.ThirdImageScale;
				if (GrayscaleButton != null)
				{
					if (_isGrayscaleEnabled || _isSecondImageGrayscaleEnabled || _isThirdImageGrayscaleEnabled)
					{
						GrayscaleButton.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(173, 216, 230));
					}
					else
					{
						GrayscaleButton.Background = new SolidColorBrush(Colors.White);
					}
				}
				UpdateImageDimensionsDisplay();
				if (_compositorService != null)
				{
					if (!string.IsNullOrEmpty(_selectedLayout))
					{
						_autoPrintLayout = _selectedLayout;
						LogMessage("Auto print layout updated to: " + _autoPrintLayout + " (from loaded profile)");
					}
					string text = Layout1PathTextBox.Text;
					string text2 = OutputFolderTextBox.Text;
					if (!string.IsNullOrEmpty(text) && File.Exists(text) && !string.IsNullOrEmpty(text2) && Directory.Exists(text2))
					{
						_compositorService = new ImageCompositorService(text, text2);
						LogMessage("Compositor service updated with new template and output folder");
					}
					LogMessage("New profile settings will be applied to future images in auto-print mode");
				}
				if (_inputFolderImages.Count > 0 && !string.IsNullOrEmpty(Layout1PathTextBox.Text) && File.Exists(Layout1PathTextBox.Text))
				{
					_currentImageIndex = 0;
					if (_imageCountMode == 1)
					{
						LoadAndDisplayImage(_inputFolderImages[0]);
					}
					else if (_imageCountMode == 2)
					{
						LoadAndDisplayMultipleImages();
					}
					else if (_imageCountMode == 3)
					{
						LoadAndDisplayMultipleImages();
					}
				}
				else if (!string.IsNullOrEmpty(Layout1PathTextBox.Text) && File.Exists(Layout1PathTextBox.Text) && !string.IsNullOrEmpty(_currentInputImagePath) && File.Exists(_currentInputImagePath))
				{
					UpdatePreview();
				}
				LogMessage("Profile loaded: " + Path.GetFileName(profileFilePath));
			}
			finally
			{
				_updatingControls = false;
			}
		}
		catch (Exception ex)
		{
			System.Windows.MessageBox.Show("Error loading profile: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
		}
	}

	private void SaveProfile_Click(object sender, RoutedEventArgs e)
	{
		string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
		string text = Path.Combine(baseDirectory, "profile");
		if (!Directory.Exists(text))
		{
			Directory.CreateDirectory(text);
		}
		Microsoft.Win32.SaveFileDialog saveFileDialog = new Microsoft.Win32.SaveFileDialog
		{
			Filter = "Profile files (*.json)|*.json|All files (*.*)|*.*",
			Title = "Save Profile",
			InitialDirectory = text,
			DefaultExt = "json"
		};
		if (saveFileDialog.ShowDialog() == true)
		{
			try
			{
				string fileName = saveFileDialog.FileName;
				ProfileData profileData = new ProfileData();
				profileData.TemplateFilePath = Layout1PathTextBox.Text;
				profileData.InputFolder = InputFolderTextBox.Text;
				profileData.OutputFolder = OutputFolderTextBox.Text;
				profileData.Width = _fixedImageWidth;
				profileData.Height = _fixedImageHeight;
				profileData.IsGrayscaleEnabled = _isGrayscaleEnabled;
				profileData.PositionX = (int)PositionXSlider.Value;
				profileData.PositionY = (int)PositionYSlider.Value;
				profileData.Scale = (float)ScaleSlider.Value;
				profileData.ImageCountMode = _imageCountMode;
				profileData.SelectedLayout = _selectedLayout;
				profileData.PreviewZoomPercent = _zoomLevel * 100.0;
				profileData.SecondImageWidth = _fixedSecondImageWidth;
				profileData.SecondImageHeight = _fixedSecondImageHeight;
				profileData.IsSecondImageGrayscaleEnabled = _isSecondImageGrayscaleEnabled;
				profileData.SecondImagePositionX = (int)SecondImagePositionXSlider.Value;
				profileData.SecondImagePositionY = (int)SecondImagePositionYSlider.Value;
				profileData.SecondImageScale = (float)SecondImageScaleSlider.Value;
				profileData.ThirdImageWidth = _fixedThirdImageWidth;
				profileData.ThirdImageHeight = _fixedThirdImageHeight;
				profileData.IsThirdImageGrayscaleEnabled = _isThirdImageGrayscaleEnabled;
				profileData.ThirdImagePositionX = (int)ThirdImagePositionXSlider.Value;
				profileData.ThirdImagePositionY = (int)ThirdImagePositionYSlider.Value;
				profileData.ThirdImageScale = (float)ThirdImageScaleSlider.Value;
				profileData.PreviewBackgroundColor = ((PreviewBorder.Background is SolidColorBrush { Color: var color }) ? color.ToString() : "#FFFFFFFF");
				profileData.UseInternalPrintFormat = _useInternalPrintFormat;
				ProfileData value = profileData;
				JsonSerializerOptions options = new JsonSerializerOptions
				{
					WriteIndented = true
				};
				string contents = JsonSerializer.Serialize(value, options);
				File.WriteAllText(fileName, contents);
				_currentProfilePath = fileName;
				LogMessage("Profile saved: " + Path.GetFileName(fileName));
				System.Windows.MessageBox.Show("Profile saved successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Asterisk);
			}
			catch (Exception ex)
			{
				System.Windows.MessageBox.Show("Error saving profile: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
			}
		}
	}

	private void DeleteProfile_Click(object sender, RoutedEventArgs e)
	{
		if (string.IsNullOrEmpty(_currentProfilePath) || !File.Exists(_currentProfilePath))
		{
			System.Windows.MessageBox.Show("No profile is currently loaded. Please load a profile first.", "No Profile Loaded", MessageBoxButton.OK, MessageBoxImage.Asterisk);
			return;
		}
		string currentProfilePath = _currentProfilePath;
		string fileName = Path.GetFileName(currentProfilePath);
		MessageBoxResult messageBoxResult = System.Windows.MessageBox.Show("Are you sure you want to delete '" + fileName + "'?", "Delete Profile", MessageBoxButton.YesNo, MessageBoxImage.Question);
		if (messageBoxResult != MessageBoxResult.Yes)
		{
			return;
		}
		try
		{
			File.Delete(currentProfilePath);
			_currentProfilePath = "";
			LogMessage("Profile deleted: " + fileName);
			System.Windows.MessageBox.Show("Profile '" + fileName + "' deleted successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Asterisk);
		}
		catch (Exception ex)
		{
			System.Windows.MessageBox.Show("Error deleting profile: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
		}
	}

	private void AddTemplate_Click(object sender, RoutedEventArgs e)
	{
		string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
		_templateFolder = Path.Combine(baseDirectory, "template");
		if (!Directory.Exists(_templateFolder))
		{
			Directory.CreateDirectory(_templateFolder);
		}
		EnsureTemplateFolderWatcher();
		Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog
		{
			Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files (*.*)|*.*",
			Title = "Select Template File to Add"
		};
		if (openFileDialog.ShowDialog() != true)
		{
			return;
		}
		try
		{
			string fileName = openFileDialog.FileName;
			string fileName2 = Path.GetFileName(fileName);
			string text = Path.Combine(_templateFolder, fileName2);
			int num = 1;
			string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName2);
			string extension = Path.GetExtension(fileName2);
			while (File.Exists(text))
			{
				fileName2 = $"{fileNameWithoutExtension}_{num}{extension}";
				text = Path.Combine(_templateFolder, fileName2);
				num++;
			}
			File.Copy(fileName, text);
			ConvertTemplateTo96DpiIfNeeded(text);
			LogMessage("Template added: " + Path.GetFileName(text));
			LoadTemplates();
			if (_templateFiles.Count > 0)
			{
				_currentTemplateIndex = _templateFiles.Count - 1;
				LoadTemplate(_currentTemplateIndex);
			}
		}
		catch (Exception ex)
		{
			System.Windows.MessageBox.Show("Error adding template: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
		}
	}

	private void DeleteTemplate_Click(object sender, RoutedEventArgs e)
	{
		if (_currentTemplateIndex >= 0 && _currentTemplateIndex < _templateFiles.Count)
		{
			string path = _templateFiles[_currentTemplateIndex];
			string fileName = Path.GetFileName(path);
			MessageBoxResult messageBoxResult = System.Windows.MessageBox.Show("Are you sure you want to delete '" + fileName + "'?", "Delete Template", MessageBoxButton.YesNo, MessageBoxImage.Question);
			if (messageBoxResult != MessageBoxResult.Yes)
			{
				return;
			}
			try
			{
				File.Delete(path);
				LogMessage("Template deleted: " + fileName);
				LoadTemplates();
				if (_templateFiles.Count > 0)
				{
					if (_currentTemplateIndex >= _templateFiles.Count)
					{
						_currentTemplateIndex = _templateFiles.Count - 1;
					}
					LoadTemplate(_currentTemplateIndex);
				}
				else
				{
					Layout1PathTextBox.Text = "";
					OutputPreview.Source = null;
				}
				return;
			}
			catch (Exception ex)
			{
				System.Windows.MessageBox.Show("Error deleting template: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
				return;
			}
		}
		System.Windows.MessageBox.Show("No template selected to delete.", "No Template", MessageBoxButton.OK, MessageBoxImage.Asterisk);
	}

	private void NextTemplate_Click(object sender, RoutedEventArgs e)
	{
		if (_useInternalPrintFormat && string.IsNullOrWhiteSpace(_selectedLayout))
		{
			System.Windows.MessageBox.Show("Please select the page layout format first !!!", "No Layout Selected", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
		else if (_templateFiles.Count != 0)
		{
			_currentTemplateIndex++;
			if (_currentTemplateIndex >= _templateFiles.Count)
			{
				_currentTemplateIndex = 0;
			}
			LoadTemplate(_currentTemplateIndex);
		}
	}

	private void PrevTemplate_Click(object sender, RoutedEventArgs e)
	{
		if (_useInternalPrintFormat && string.IsNullOrWhiteSpace(_selectedLayout))
		{
			System.Windows.MessageBox.Show("Please select the page layout format first !!!", "No Layout Selected", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
		else if (_templateFiles.Count != 0)
		{
			_currentTemplateIndex--;
			if (_currentTemplateIndex < 0)
			{
				_currentTemplateIndex = _templateFiles.Count - 1;
			}
			LoadTemplate(_currentTemplateIndex);
		}
	}

	private void SavePreviewAs_Click(object sender, RoutedEventArgs e)
	{
		if (OutputPreview.Source == null)
		{
			System.Windows.MessageBox.Show("No preview to save. Please generate a preview first.", "No Preview", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			return;
		}
		System.Windows.Forms.SaveFileDialog saveFileDialog = new System.Windows.Forms.SaveFileDialog
		{
			Filter = "PNG Image|*.png|JPEG Image|*.jpg|Bitmap Image|*.bmp",
			FileName = $"FrameComposite_{DateTime.Now:yyyyMMdd_HHmmss}"
		};
		if (saveFileDialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
		{
			return;
		}
		try
		{
			PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
			pngBitmapEncoder.Frames.Add(BitmapFrame.Create((BitmapSource)OutputPreview.Source));
			using (FileStream stream = File.Create(saveFileDialog.FileName))
			{
				pngBitmapEncoder.Save(stream);
			}
			LogMessage("Preview saved to: " + saveFileDialog.FileName);
		}
		catch (Exception ex)
		{
			System.Windows.MessageBox.Show("Error saving preview: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
		}
	}

	private void ProcessAllImagesInFolder()
	{
		try
		{
			string text = InputFolderTextBox.Text;
			string[] array = Directory.GetFiles(text, "*.*", SearchOption.TopDirectoryOnly).Where(delegate(string f)
			{
				string text7 = Path.GetExtension(f).ToLower();
				int result;
				switch (text7)
				{
				default:
					result = ((text7 == ".gif") ? 1 : 0);
					break;
				case ".jpg":
				case ".jpeg":
				case ".png":
				case ".bmp":
					result = 1;
					break;
				}
				return (byte)result != 0;
			}).ToArray();
			if (array.Length == 0)
			{
				System.Windows.MessageBox.Show("No image files found in the input folder.", "No Images", MessageBoxButton.OK, MessageBoxImage.Asterisk);
				return;
			}
			if (_compositorService == null)
			{
				_compositorService = new ImageCompositorService(Layout1PathTextBox.Text, OutputFolderTextBox.Text);
			}
			int num = 0;
			int num2 = 0;
			if (_imageCountMode == 1)
			{
				int positionX = (int)PositionXSlider.Value;
				int positionY = (int)PositionYSlider.Value;
				float scale = (float)ScaleSlider.Value;
				for (int num3 = 0; num3 < array.Length; num3++)
				{
					try
					{
						string text2 = array[num3];
						(int effectiveFixedWidth, int effectiveFixedHeight, float effectiveScale) tuple = CalculateEffectiveSize(_fixedImageWidth, _fixedImageHeight, scale);
						int item = tuple.effectiveFixedWidth;
						int item2 = tuple.effectiveFixedHeight;
						float item3 = tuple.effectiveScale;
						string layout = ((!string.IsNullOrWhiteSpace(_autoPrintLayout)) ? _autoPrintLayout : _selectedLayout);
						(int widthPixels, int heightPixels) paperSizePixelsForLayout = GetPaperSizePixelsForLayout(layout);
						int item4 = paperSizePixelsForLayout.widthPixels;
						int item5 = paperSizePixelsForLayout.heightPixels;
						string text3 = _compositorService.CompositeImage(text2, positionX, positionY, item3, item, item2, _isGrayscaleEnabled, item4, item5);
						if (!string.IsNullOrEmpty(text3) && File.Exists(text3))
						{
							num++;
							_processedFiles.Add(text2);
							_lastProcessedImageIndex = num3;
						}
					}
					catch (Exception ex)
					{
						num2++;
						LogMessage("Error processing " + Path.GetFileName(array[num3]) + ": " + ex.Message);
					}
				}
			}
			else if (_imageCountMode == 2)
			{
				int num4 = array.Length / 2;
				for (int num5 = 0; num5 < num4; num5++)
				{
					try
					{
						int num6 = num5 * 2;
						int num7 = num6 + 1;
						if (num6 >= array.Length || num7 >= array.Length)
						{
							break;
						}
						List<(string, int, int, float, int, int, bool)> list = new List<(string, int, int, float, int, int, bool)>();
						int item6 = (int)PositionXSlider.Value;
						int item7 = (int)PositionYSlider.Value;
						float item8 = (float)ScaleSlider.Value;
						list.Add((array[num6], item6, item7, item8, _fixedImageWidth, _fixedImageHeight, _isGrayscaleEnabled));
						int item9 = (int)SecondImagePositionXSlider.Value;
						int item10 = (int)SecondImagePositionYSlider.Value;
						float item11 = (float)SecondImageScaleSlider.Value;
						list.Add((array[num7], item9, item10, item11, _fixedSecondImageWidth, _fixedSecondImageHeight, _isSecondImageGrayscaleEnabled));
						string layout2 = ((!string.IsNullOrWhiteSpace(_autoPrintLayout)) ? _autoPrintLayout : _selectedLayout);
						(int widthPixels, int heightPixels) paperSizePixelsForLayout2 = GetPaperSizePixelsForLayout(layout2);
						int item12 = paperSizePixelsForLayout2.widthPixels;
						int item13 = paperSizePixelsForLayout2.heightPixels;
						string text4 = _compositorService.CompositeMultipleImages(list, item12, item13);
						if (!string.IsNullOrEmpty(text4) && File.Exists(text4))
						{
							num++;
							_processedFiles.Add(array[num6]);
							_processedFiles.Add(array[num7]);
							_lastProcessedImageIndex = num7;
						}
						continue;
					}
					catch (Exception ex2)
					{
						num2++;
						LogMessage("Error processing pair starting at " + Path.GetFileName(array[num5 * 2]) + ": " + ex2.Message);
						continue;
					}
				}
			}
			else if (_imageCountMode == 3)
			{
				int num8 = array.Length / 3;
				for (int num9 = 0; num9 < num8; num9++)
				{
					try
					{
						int num10 = num9 * 3;
						int num11 = num10 + 1;
						int num12 = num10 + 2;
						if (num10 >= array.Length || num11 >= array.Length || num12 >= array.Length)
						{
							break;
						}
						List<(string, int, int, float, int, int, bool)> list2 = new List<(string, int, int, float, int, int, bool)>();
						int item14 = (int)PositionXSlider.Value;
						int item15 = (int)PositionYSlider.Value;
						float scale2 = (float)ScaleSlider.Value;
						var (item16, item17, item18) = CalculateEffectiveSize(_fixedImageWidth, _fixedImageHeight, scale2);
						list2.Add((array[num10], item14, item15, item18, item16, item17, _isGrayscaleEnabled));
						int item19 = (int)SecondImagePositionXSlider.Value;
						int item20 = (int)SecondImagePositionYSlider.Value;
						float scale3 = (float)SecondImageScaleSlider.Value;
						var (item21, item22, item23) = CalculateEffectiveSize(_fixedSecondImageWidth, _fixedSecondImageHeight, scale3);
						list2.Add((array[num11], item19, item20, item23, item21, item22, _isSecondImageGrayscaleEnabled));
						int item24 = (int)ThirdImagePositionXSlider.Value;
						int item25 = (int)ThirdImagePositionYSlider.Value;
						float scale4 = (float)ThirdImageScaleSlider.Value;
						var (item26, item27, item28) = CalculateEffectiveSize(_fixedThirdImageWidth, _fixedThirdImageHeight, scale4);
						list2.Add((array[num12], item24, item25, item28, item26, item27, _isThirdImageGrayscaleEnabled));
						string layout3 = ((!string.IsNullOrWhiteSpace(_autoPrintLayout)) ? _autoPrintLayout : _selectedLayout);
						(int widthPixels, int heightPixels) paperSizePixelsForLayout3 = GetPaperSizePixelsForLayout(layout3);
						int item29 = paperSizePixelsForLayout3.widthPixels;
						int item30 = paperSizePixelsForLayout3.heightPixels;
						string text5 = _compositorService.CompositeMultipleImages(list2, item29, item30);
						if (!string.IsNullOrEmpty(text5) && File.Exists(text5))
						{
							num++;
							_processedFiles.Add(array[num10]);
							_processedFiles.Add(array[num11]);
							_processedFiles.Add(array[num12]);
							_lastProcessedImageIndex = num12;
						}
						continue;
					}
					catch (Exception ex3)
					{
						num2++;
						LogMessage("Error processing triplet starting at " + Path.GetFileName(array[num9 * 3]) + ": " + ex3.Message);
						continue;
					}
				}
			}
			string text6 = $"Processing complete!\n\nProcessed: {num} images";
			if (num2 > 0)
			{
				text6 += $"\nErrors: {num2} images";
			}
			System.Windows.MessageBox.Show(text6, "Processing Complete", MessageBoxButton.OK, MessageBoxImage.Asterisk);
		}
		catch (Exception ex4)
		{
			System.Windows.MessageBox.Show("Error processing images: " + ex4.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
		}
	}

	private void UpdatePreview()
	{
		try
		{
			if (string.IsNullOrEmpty(Layout1PathTextBox.Text) || !File.Exists(Layout1PathTextBox.Text))
			{
				return;
			}
			string text = Path.Combine(Path.GetTempPath(), "FrameCompositorPreview");
			if (!Directory.Exists(text))
			{
				Directory.CreateDirectory(text);
			}
			using ImageCompositorService imageCompositorService = new ImageCompositorService(Layout1PathTextBox.Text, text);
			if (_imageCountMode == 1)
			{
				if (!string.IsNullOrEmpty(_currentInputImagePath) && File.Exists(_currentInputImagePath))
				{
					int positionX = (int)PositionXSlider.Value;
					int positionY = (int)PositionYSlider.Value;
					float scale = (float)ScaleSlider.Value;
					(int effectiveFixedWidth, int effectiveFixedHeight, float effectiveScale) tuple = CalculateEffectiveSize(_fixedImageWidth, _fixedImageHeight, scale);
					int item = tuple.effectiveFixedWidth;
					int item2 = tuple.effectiveFixedHeight;
					float item3 = tuple.effectiveScale;
					string text2 = ((!_useInternalPrintFormat) ? "Letter" : ((!string.IsNullOrWhiteSpace(_autoPrintLayout)) ? _autoPrintLayout : _selectedLayout));
					int? paperWidth = null;
					int? paperHeight = null;
					if (!string.IsNullOrWhiteSpace(text2))
					{
						(int widthPixels, int heightPixels) paperSizePixelsForLayout = GetPaperSizePixelsForLayout(text2);
						int item4 = paperSizePixelsForLayout.widthPixels;
						int item5 = paperSizePixelsForLayout.heightPixels;
						paperWidth = item4;
						paperHeight = item5;
					}
					string text3 = imageCompositorService.CompositeImage(_currentInputImagePath, positionX, positionY, item3, item, item2, _isGrayscaleEnabled, paperWidth, paperHeight);
					if (!string.IsNullOrEmpty(text3) && File.Exists(text3))
					{
						LoadPreviewImage(OutputPreview, text3);
					}
				}
				return;
			}
			List<(string, int, int, float, int, int, bool)> list = new List<(string, int, int, float, int, int, bool)>();
			if (!string.IsNullOrEmpty(_currentInputImagePath) && File.Exists(_currentInputImagePath))
			{
				int item6 = (int)PositionXSlider.Value;
				int item7 = (int)PositionYSlider.Value;
				float num = (float)ScaleSlider.Value;
				if (num == 100f && _fixedImageWidth == 0 && _fixedImageHeight == 0)
				{
					num = 25f;
				}
				var (item8, item9, item10) = CalculateEffectiveSize(_fixedImageWidth, _fixedImageHeight, num);
				list.Add((_currentInputImagePath, item6, item7, item10, item8, item9, _isGrayscaleEnabled));
			}
			if (_imageCountMode >= 2 && !string.IsNullOrEmpty(_currentSecondImagePath) && File.Exists(_currentSecondImagePath))
			{
				int num2 = (int)SecondImagePositionXSlider.Value;
				int num3 = (int)SecondImagePositionYSlider.Value;
				float num4 = (float)SecondImageScaleSlider.Value;
				if (num4 == 100f && _fixedSecondImageWidth == 0 && _fixedSecondImageHeight == 0)
				{
					num4 = 25f;
					if (!_updatingControls)
					{
						_updatingControls = true;
						SecondImageScaleSlider.Value = 25.0;
						SecondImageScaleTextBox.Text = "25";
						_updatingControls = false;
					}
				}
				var (item11, item12, item13) = CalculateEffectiveSize(_fixedSecondImageWidth, _fixedSecondImageHeight, num4);
				if (_imageCountMode == 2 && num2 == 0 && num3 == 0)
				{
					num2 = 200;
					if (!_updatingControls)
					{
						_updatingControls = true;
						SecondImagePositionXSlider.Value = 200.0;
						SecondImagePositionXTextBox.Text = "200";
						_updatingControls = false;
					}
				}
				list.Add((_currentSecondImagePath, num2, num3, item13, item11, item12, _isSecondImageGrayscaleEnabled));
			}
			if (_imageCountMode == 3 && !string.IsNullOrEmpty(_currentThirdImagePath) && File.Exists(_currentThirdImagePath))
			{
				int num5 = (int)ThirdImagePositionXSlider.Value;
				int num6 = (int)ThirdImagePositionYSlider.Value;
				float num7 = (float)ThirdImageScaleSlider.Value;
				if (num7 == 100f && _fixedThirdImageWidth == 0 && _fixedThirdImageHeight == 0)
				{
					num7 = 25f;
					if (!_updatingControls)
					{
						_updatingControls = true;
						ThirdImageScaleSlider.Value = 25.0;
						ThirdImageScaleTextBox.Text = "25";
						_updatingControls = false;
					}
				}
				var (item14, item15, item16) = CalculateEffectiveSize(_fixedThirdImageWidth, _fixedThirdImageHeight, num7);
				if (num5 == 0 && num6 == 0)
				{
					num6 = 200;
					if (!_updatingControls)
					{
						_updatingControls = true;
						ThirdImagePositionYSlider.Value = 200.0;
						ThirdImagePositionYTextBox.Text = "200";
						_updatingControls = false;
					}
				}
				list.Add((_currentThirdImagePath, num5, num6, item16, item14, item15, _isThirdImageGrayscaleEnabled));
			}
			if (list.Count > 0)
			{
				string text4 = ((!_useInternalPrintFormat) ? "Letter" : ((!string.IsNullOrWhiteSpace(_autoPrintLayout)) ? _autoPrintLayout : _selectedLayout));
				int? paperWidth2 = null;
				int? paperHeight2 = null;
				if (!string.IsNullOrWhiteSpace(text4))
				{
					(int widthPixels, int heightPixels) paperSizePixelsForLayout2 = GetPaperSizePixelsForLayout(text4);
					int item17 = paperSizePixelsForLayout2.widthPixels;
					int item18 = paperSizePixelsForLayout2.heightPixels;
					paperWidth2 = item17;
					paperHeight2 = item18;
				}
				string text5 = imageCompositorService.CompositeMultipleImages(list, paperWidth2, paperHeight2);
				if (!string.IsNullOrEmpty(text5) && File.Exists(text5))
				{
					LoadPreviewImage(OutputPreview, text5);
				}
			}
		}
		catch (Exception ex)
		{
			LogMessage("Error updating preview: " + ex.Message);
		}
	}

	private void LogMessage(string message)
	{
	}

	private void ZoomIn_Click(object sender, RoutedEventArgs e)
	{
		_zoomLevel = Math.Min(_zoomLevel * 1.2, 10.0);
		UpdateZoom();
	}

	private void ZoomOut_Click(object sender, RoutedEventArgs e)
	{
		_zoomLevel = Math.Max(_zoomLevel / 1.2, 0.1);
		UpdateZoom();
	}

	private void ResetZoom_Click(object sender, RoutedEventArgs e)
	{
		_zoomLevel = 1.0;
		UpdateZoom();
	}

	private void UpdateZoom()
	{
		if (PreviewZoomTransform == null)
		{
			return;
		}
		PreviewZoomTransform.ScaleX = _zoomLevel;
		PreviewZoomTransform.ScaleY = _zoomLevel;
		if (!_updatingZoomFromTextBox && ZoomLevelTextBox != null)
		{
			ZoomLevelTextBox.Text = $"{_zoomLevel * 100.0:F0}";
		}
		if (PreviewScrollViewer == null)
		{
			return;
		}
		((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)delegate
		{
			if (PreviewScrollViewer.ExtentWidth < PreviewScrollViewer.ViewportWidth)
			{
				PreviewScrollViewer.ScrollToHorizontalOffset((PreviewScrollViewer.ExtentWidth - PreviewScrollViewer.ViewportWidth) / 2.0);
			}
			if (PreviewScrollViewer.ExtentHeight < PreviewScrollViewer.ViewportHeight)
			{
				PreviewScrollViewer.ScrollToVerticalOffset((PreviewScrollViewer.ExtentHeight - PreviewScrollViewer.ViewportHeight) / 2.0);
			}
		}, (DispatcherPriority)6, Array.Empty<object>());
	}

	private void PreviewScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Invalid comparison between Unknown and I4
		if ((int)Keyboard.Modifiers == 2)
		{
			if (e.Delta > 0)
			{
				ZoomIn_Click(sender, e);
			}
			else
			{
				ZoomOut_Click(sender, e);
			}
			e.Handled = true;
		}
	}

	private void ZoomLevelTextBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (!_updatingZoomFromTextBox)
		{
			System.Windows.Controls.TextBox textBox = sender as System.Windows.Controls.TextBox;
			if (textBox == null)
			{
			}
		}
	}

	private void ZoomLevelTextBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Invalid comparison between Unknown and I4
		if ((int)e.Key == 6)
		{
			ApplyZoomFromTextBox(sender);
		}
	}

	private void ZoomLevelTextBox_LostFocus(object sender, RoutedEventArgs e)
	{
		ApplyZoomFromTextBox(sender);
	}

	private void ApplyZoomFromTextBox(object sender)
	{
		if (sender is System.Windows.Controls.TextBox textBox)
		{
			if (double.TryParse(textBox.Text, out var result))
			{
				double val = result / 100.0;
				val = Math.Max(0.1, Math.Min(10.0, val));
				_zoomLevel = val;
				UpdateZoom();
			}
			else
			{
				_updatingZoomFromTextBox = true;
				textBox.Text = $"{_zoomLevel * 100.0:F0}";
				_updatingZoomFromTextBox = false;
			}
		}
	}

	private (float widthInches, float heightInches) GetPaperSizeDimensions()
	{
		return GetPaperSizeDimensionsForLayout(_selectedLayout);
	}

	private (float widthInches, float heightInches) GetPaperSizeDimensionsForLayout(string layout)
	{
		if (1 == 0)
		{
		}
		(float, float) result = layout switch
		{
			"A4" => (8.27f, 11.69f), 
			"Legal" => (8.5f, 14f), 
			"Letter" => (8.5f, 11f), 
			"Half letter" => (5.5f, 8.5f), 
			_ => (8.5f, 11f), 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private (int widthPixels, int heightPixels) GetPaperSizePixelsForLayout(string layout)
	{
		var (num, num2) = GetPaperSizeDimensionsForLayout(layout);
		return (widthPixels: (int)(num * 300f), heightPixels: (int)(num2 * 300f));
	}

	private void PrintImage(string imagePath, string? explicitLayout = null)
	{
		try
		{
			string value = Path.GetExtension(imagePath).ToLower();
			string[] source = new string[5] { ".jpg", ".jpeg", ".png", ".bmp", ".gif" };
			if (!source.Contains(value) || _printedFiles.Contains(imagePath))
			{
				return;
			}
			Thread.Sleep(500);
			if (!File.Exists(imagePath))
			{
				LogMessage("File no longer exists for printing: " + Path.GetFileName(imagePath));
				return;
			}
			int num = 10;
			int num2 = 0;
			long num3 = 0L;
			while (num2 < num)
			{
				try
				{
					FileInfo fileInfo = new FileInfo(imagePath);
					long length = fileInfo.Length;
					if (length == num3 && length > 0)
					{
						break;
					}
					num3 = length;
					Thread.Sleep(300);
					num2++;
					continue;
				}
				catch
				{
					Thread.Sleep(300);
					num2++;
					continue;
				}
			}
			string layoutToUse = ((!string.IsNullOrWhiteSpace(explicitLayout)) ? explicitLayout : ((!string.IsNullOrWhiteSpace(_autoPrintLayout)) ? _autoPrintLayout : _selectedLayout));
			if (_useInternalPrintFormat && string.IsNullOrWhiteSpace(layoutToUse))
			{
				LogMessage("Cannot print " + Path.GetFileName(imagePath) + ": No layout format selected");
				return;
			}
			string text = (_useInternalPrintFormat ? layoutToUse : (string.IsNullOrWhiteSpace(layoutToUse) ? "printer default paper" : layoutToUse));
			LogMessage("Printing image: " + Path.GetFileName(imagePath) + " with " + text);
			System.Drawing.Image savedImage = System.Drawing.Image.FromFile(imagePath);
			try
			{
				using PrintDocument printDocument = new PrintDocument();
				PrinterSettings printerSettings = new PrinterSettings();
				PaperSize paperSize = null;
				if (_useInternalPrintFormat)
				{
					paperSize = GetPaperSizeForPrinting(printerSettings, layoutToUse);
					if (paperSize != null)
					{
						printerSettings.DefaultPageSettings.PaperSize = paperSize;
						printerSettings.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
						printDocument.PrinterSettings = printerSettings;
						printDocument.DefaultPageSettings.PaperSize = paperSize;
						printDocument.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
						LogMessage($"Paper size set to: {paperSize.PaperName} ({(float)paperSize.Width / 100f}\" x {(float)paperSize.Height / 100f}\") for layout: {layoutToUse}");
					}
					else
					{
						printDocument.PrinterSettings = printerSettings;
						printDocument.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
						LogMessage("Warning: Could not find paper size for " + layoutToUse + ", using default printer paper size");
					}
				}
				else
				{
					paperSize = null;
					printerSettings.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
					printDocument.PrinterSettings = printerSettings;
					printDocument.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
					LogMessage("Internal setting disabled: using printer's default paper size and zero margins.");
				}
				printDocument.PrintPage += delegate(object sender, PrintPageEventArgs e)
				{
					if (paperSize != null && e.PageSettings.PaperSize.PaperName != paperSize.PaperName)
					{
						LogMessage("Warning: Paper size mismatch. Expected: " + paperSize.PaperName + ", Got: " + e.PageSettings.PaperSize.PaperName);
					}
					float dpiX = e.Graphics.DpiX;
					float dpiY = e.Graphics.DpiY;
					RectangleF rect;
					if (_useInternalPrintFormat)
					{
						rect = e.MarginBounds;
						if (rect.Width <= 0f || rect.Height <= 0f)
						{
							RectangleF printableArea = e.PageSettings.PrintableArea;
							rect = new RectangleF(printableArea.X * dpiX / 100f, printableArea.Y * dpiY / 100f, printableArea.Width * dpiX / 100f, printableArea.Height * dpiY / 100f);
						}
					}
					else
					{
						rect = e.MarginBounds;
						if (rect.Width <= 0f || rect.Height <= 0f)
						{
							RectangleF printableArea2 = e.PageSettings.PrintableArea;
							rect = new RectangleF(printableArea2.X * dpiX / 100f, printableArea2.Y * dpiY / 100f, printableArea2.Width * dpiX / 100f, printableArea2.Height * dpiY / 100f);
						}
						float num4 = 0.15f;
						float num5 = dpiY * num4;
						if (rect.Height - num5 > 0f)
						{
							rect = new RectangleF(rect.X, rect.Y, rect.Width, rect.Height - num5);
						}
					}
					if (_useInternalPrintFormat)
					{
						float num6 = 0f;
						float num7 = 0f;
						float num8 = 0f;
						float num9 = 0f;
						if (layoutToUse.Equals("Legal", StringComparison.OrdinalIgnoreCase))
						{
							float num10 = 0.0023999999f;
							float num11 = 1f / 48f;
							num6 = 0f;
							num7 = 0.05f;
							num8 = num10 * 0.8f;
							num9 = num11 * 3f / 5f;
						}
						else if (layoutToUse.Equals("Half letter", StringComparison.OrdinalIgnoreCase))
						{
							float num12 = 0.013333333f;
							float num13 = 0.04f;
							float num14 = 0.02f;
							num6 = num14 * 3f / 5f;
							num7 = 0.06f;
							num8 = num12 * 0.5f;
							num9 = num13 * 3f / 5f;
						}
						else if (layoutToUse.Equals("Letter", StringComparison.OrdinalIgnoreCase))
						{
							float num15 = 0.012f;
							float num16 = 0.03f;
							float num17 = 0.022499999f;
							num6 = num17 * 3f / 5f;
							num7 = 0.075f;
							num8 = num15 * 3f / 5f;
							num9 = num16 * 3f / 5f;
						}
						if (num6 > 0f || num7 > 0f || num8 > 0f || num9 > 0f)
						{
							float num18 = dpiX * num6;
							float num19 = dpiX * num7;
							float num20 = dpiY * num8;
							float num21 = dpiY * num9;
							float x = rect.X + num18;
							float y = rect.Y + num20;
							float num22 = rect.Width - num18 - num19;
							float num23 = rect.Height - num20 - num21;
							if (num22 > 0f && num23 > 0f)
							{
								rect = new RectangleF(x, y, num22, num23);
							}
						}
					}
					if (!_useInternalPrintFormat)
					{
						e.Graphics.DrawImage(savedImage, rect);
						LogMessage($"Drawing image into printer's printable area: {rect.Width:F2}x{rect.Height:F2} px");
						e.HasMorePages = false;
					}
					else
					{
						float num24 = ((savedImage.HorizontalResolution > 0f) ? savedImage.HorizontalResolution : 300f);
						float num25 = ((savedImage.VerticalResolution > 0f) ? savedImage.VerticalResolution : 300f);
						float num26 = (float)savedImage.Width / num24;
						float num27 = (float)savedImage.Height / num25;
						float num28 = num26 * dpiX;
						float num29 = num27 * dpiY;
						float val = rect.Width / num28;
						float val2 = rect.Height / num29;
						float num30 = Math.Min(1f, Math.Min(val, val2));
						float num31 = num28 * num30;
						float num32 = num29 * num30;
						float num33 = rect.X + (rect.Width - num31) / 2f;
						float num34 = ((!layoutToUse.Equals("Half letter", StringComparison.OrdinalIgnoreCase)) ? (rect.Y + (rect.Height - num32) * 0.25f) : rect.Y);
						LogMessage($"Saved image size: {savedImage.Width}x{savedImage.Height} pixels (at {num24:F1}x{num25:F1} DPI = {num26:F3}\" x {num27:F3}\")");
						LogMessage($"Printable area: {rect.Width:F2}x{rect.Height:F2} pixels (at {dpiX:F0}x{dpiY:F0} DPI)");
						LogMessage($"Target print size: {num28:F2}x{num29:F2} pixels (1:1 scale at printer DPI)");
						LogMessage($"Final print size: {num31:F2}x{num32:F2} pixels (scale={num30:F4})");
						LogMessage($"Drawing at: X={num33:F2}, Y={num34:F2}");
						e.Graphics.DrawImage(savedImage, num33, num34, num31, num32);
						e.HasMorePages = false;
					}
				};
				printDocument.Print();
				_printedFiles.Add(imagePath);
				LogMessage($"Successfully printed: {Path.GetFileName(imagePath)} with {layoutToUse} layout");
			}
			finally
			{
				if (savedImage != null)
				{
					((IDisposable)savedImage).Dispose();
				}
			}
		}
		catch (Exception ex)
		{
			LogMessage("Error printing image " + Path.GetFileName(imagePath) + ": " + ex.Message);
		}
	}

	private PaperSize? GetPaperSizeForPrinting(PrinterSettings printerSettings, string? layout = null)
	{
		string text = layout ?? _selectedLayout;
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		(float widthInches, float heightInches) paperSizeDimensionsForLayout = GetPaperSizeDimensionsForLayout(text);
		float item = paperSizeDimensionsForLayout.widthInches;
		float item2 = paperSizeDimensionsForLayout.heightInches;
		int num = (int)(item * 100f);
		int num2 = (int)(item2 * 100f);
		foreach (PaperSize paperSize4 in printerSettings.PaperSizes)
		{
			string text2 = paperSize4.PaperName.ToLower();
			switch (text.ToLower())
			{
			case "a4":
				if (text2.Contains("a4") && Math.Abs(paperSize4.Width - num) <= 5 && Math.Abs(paperSize4.Height - num2) <= 5)
				{
					return paperSize4;
				}
				break;
			case "legal":
				if (text2.Contains("legal") && Math.Abs(paperSize4.Width - num) <= 5 && Math.Abs(paperSize4.Height - num2) <= 5)
				{
					return paperSize4;
				}
				break;
			case "letter":
				if (text2.Contains("letter") && Math.Abs(paperSize4.Width - num) <= 5 && Math.Abs(paperSize4.Height - num2) <= 5)
				{
					return paperSize4;
				}
				break;
			case "half letter":
				if ((text2.Contains("half") || text2.Contains("statement")) && Math.Abs(paperSize4.Width - num) <= 5 && Math.Abs(paperSize4.Height - num2) <= 5)
				{
					return paperSize4;
				}
				break;
			}
		}
		foreach (PaperSize paperSize5 in printerSettings.PaperSizes)
		{
			if (Math.Abs(paperSize5.Width - num) <= 5 && Math.Abs(paperSize5.Height - num2) <= 5)
			{
				LogMessage($"Found paper size by dimensions: {paperSize5.PaperName} ({(float)paperSize5.Width / 100f}\" x {(float)paperSize5.Height / 100f}\")");
				return paperSize5;
			}
		}
		if (text.ToLower() == "half letter")
		{
			try
			{
				PaperSize paperSize3 = new PaperSize("Half Letter", num, num2);
				paperSize3.RawKind = 0;
				LogMessage($"Created custom paper size for Half Letter: {(float)num / 100f}\" x {(float)num2 / 100f}\"");
				return paperSize3;
			}
			catch (Exception ex)
			{
				LogMessage("Could not create custom paper size: " + ex.Message);
			}
		}
		LogMessage($"Warning: Could not find matching paper size for {text}. Expected: {item}\" x {item2}\"");
		return null;
	}

	protected override void OnClosed(EventArgs e)
	{
		if (_previewUpdateTimer != null)
		{
			_previewUpdateTimer.Stop();
			_previewUpdateTimer = null;
		}
		DispatcherTimer? firstImageSizeApplyTimer = _firstImageSizeApplyTimer;
		if (firstImageSizeApplyTimer != null)
		{
			firstImageSizeApplyTimer.Stop();
		}
		_firstImageSizeApplyTimer = null;
		DispatcherTimer? secondImageSizeApplyTimer = _secondImageSizeApplyTimer;
		if (secondImageSizeApplyTimer != null)
		{
			secondImageSizeApplyTimer.Stop();
		}
		_secondImageSizeApplyTimer = null;
		DispatcherTimer? thirdImageSizeApplyTimer = _thirdImageSizeApplyTimer;
		if (thirdImageSizeApplyTimer != null)
		{
			thirdImageSizeApplyTimer.Stop();
		}
		_thirdImageSizeApplyTimer = null;
		if (_fileWatcher != null)
		{
			_fileWatcher.EnableRaisingEvents = false;
			_fileWatcher.Dispose();
		}
		if (_outputFileWatcher != null)
		{
			_outputFileWatcher.EnableRaisingEvents = false;
			_outputFileWatcher.Dispose();
		}
		_compositorService?.Dispose();
		_customMask?.Dispose();
		base.OnClosed(e);
	}

	private void SecondImageWidthUp_Click(object sender, RoutedEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		if (int.TryParse(SecondImageWidthTextBox.Text, out var result))
		{
			int num2 = result + num;
			if (num2 > 0)
			{
				SecondImageWidthTextBox.Text = num2.ToString();
				if (_previewUpdateTimer != null)
				{
					_previewUpdateTimer.Stop();
					_previewUpdateTimer.Start();
				}
			}
		}
		else
		{
			SecondImageWidthTextBox.Text = "1";
		}
	}

	private void UseInternalPrintFormatToggle_Checked(object sender, RoutedEventArgs e)
	{
		_useInternalPrintFormat = true;
		LogMessage("Internal print format enabled.");
		if (A4Button != null)
		{
			A4Button.IsEnabled = true;
		}
		if (LegalButton != null)
		{
			LegalButton.IsEnabled = true;
		}
		if (LetterButton != null)
		{
			LetterButton.IsEnabled = true;
		}
		if (HalfLetterButton != null)
		{
			HalfLetterButton.IsEnabled = true;
		}
	}

	private void UseInternalPrintFormatToggle_Unchecked(object sender, RoutedEventArgs e)
	{
		_useInternalPrintFormat = false;
		LogMessage("Internal print format disabled (using printer defaults).");
		if (A4Button != null)
		{
			A4Button.IsEnabled = false;
		}
		if (LegalButton != null)
		{
			LegalButton.IsEnabled = false;
		}
		if (LetterButton != null)
		{
			LetterButton.IsEnabled = false;
		}
		if (HalfLetterButton != null)
		{
			HalfLetterButton.IsEnabled = false;
		}
		_selectedLayout = "";
		if (_activeLayoutButton != null)
		{
			_activeLayoutButton.Background = new SolidColorBrush(Colors.White);
			_activeLayoutButton = null;
		}
	}

	private void PreviewBgColor1_Click(object sender, RoutedEventArgs e)
	{
		PreviewBorder.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#97FFCA"));
	}

	private void PreviewBgColor2_Click(object sender, RoutedEventArgs e)
	{
		PreviewBorder.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#75A1FF"));
	}

	private void PreviewBgColor3_Click(object sender, RoutedEventArgs e)
	{
		PreviewBorder.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#E2FF94"));
	}

	private void PreviewBgColor4_Click(object sender, RoutedEventArgs e)
	{
		PreviewBorder.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#7D7D7D"));
	}

	private void SecondImageWidthDown_Click(object sender, RoutedEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		if (int.TryParse(SecondImageWidthTextBox.Text, out var result))
		{
			int num2 = result - num;
			if (num2 > 0)
			{
				SecondImageWidthTextBox.Text = num2.ToString();
				if (_previewUpdateTimer != null)
				{
					_previewUpdateTimer.Stop();
					_previewUpdateTimer.Start();
				}
			}
		}
		else
		{
			SecondImageWidthTextBox.Text = "1";
		}
	}

	private void SecondImageHeightUp_Click(object sender, RoutedEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		if (int.TryParse(SecondImageHeightTextBox.Text, out var result))
		{
			int num2 = result + num;
			if (num2 > 0)
			{
				SecondImageHeightTextBox.Text = num2.ToString();
				if (_previewUpdateTimer != null)
				{
					_previewUpdateTimer.Stop();
					_previewUpdateTimer.Start();
				}
			}
		}
		else
		{
			SecondImageHeightTextBox.Text = "1";
		}
	}

	private void SecondImageHeightDown_Click(object sender, RoutedEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		if (int.TryParse(SecondImageHeightTextBox.Text, out var result))
		{
			int num2 = result - num;
			if (num2 > 0)
			{
				SecondImageHeightTextBox.Text = num2.ToString();
				if (_previewUpdateTimer != null)
				{
					_previewUpdateTimer.Stop();
					_previewUpdateTimer.Start();
				}
			}
		}
		else
		{
			SecondImageHeightTextBox.Text = "1";
		}
	}

	private void SetSecondImageSize_Click(object sender, RoutedEventArgs e)
	{
		if (int.TryParse(SecondImageWidthTextBox.Text, out var result) && int.TryParse(SecondImageHeightTextBox.Text, out var result2))
		{
			if (result > 0 && result2 > 0)
			{
				int num2;
				int num3;
				if (_previousSecondImageWidth > 0 && _previousSecondImageHeight > 0)
				{
					float num = (float)SecondImageScaleSlider.Value;
					num2 = (int)((float)_previousSecondImageWidth * (num / 100f));
					num3 = (int)((float)_previousSecondImageHeight * (num / 100f));
				}
				else if (_fixedSecondImageWidth > 0 && _fixedSecondImageHeight > 0)
				{
					float num4 = (float)SecondImageScaleSlider.Value;
					num2 = (int)((float)_fixedSecondImageWidth * (num4 / 100f));
					num3 = (int)((float)_fixedSecondImageHeight * (num4 / 100f));
				}
				else if (_originalSecondImageWidth > 0 && _originalSecondImageHeight > 0)
				{
					float num5 = (float)SecondImageScaleSlider.Value;
					num2 = (int)((float)_originalSecondImageWidth * (num5 / 100f));
					num3 = (int)((float)_originalSecondImageHeight * (num5 / 100f));
				}
				else
				{
					num2 = result;
					num3 = result2;
				}
				int num6 = num2 - result;
				int num7 = num3 - result2;
				int num8 = (int)SecondImagePositionXSlider.Value;
				int num9 = (int)SecondImagePositionYSlider.Value;
				_previousSecondImageWidth = _fixedSecondImageWidth;
				_previousSecondImageHeight = _fixedSecondImageHeight;
				_fixedSecondImageWidth = result;
				_fixedSecondImageHeight = result2;
				_updatingControls = true;
				SecondImageScaleSlider.Value = 100.0;
				SecondImageScaleTextBox.Text = "100";
				SecondImagePositionXSlider.Value = num8 - num6 / 2;
				SecondImagePositionYSlider.Value = num9 - num7 / 2;
				SecondImagePositionXTextBox.Text = ((int)SecondImagePositionXSlider.Value).ToString();
				SecondImagePositionYTextBox.Text = ((int)SecondImagePositionYSlider.Value).ToString();
				_previousSecondImageScale = 100f;
				_updatingControls = false;
				if ((!string.IsNullOrEmpty(_currentInputImagePath) && File.Exists(_currentInputImagePath)) || (!string.IsNullOrEmpty(_currentSecondImagePath) && File.Exists(_currentSecondImagePath)))
				{
					UpdatePreview();
					UpdateImageDimensionsDisplay();
				}
			}
			else
			{
				System.Windows.MessageBox.Show("Width and height must be greater than 0.", "Invalid Size", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			}
		}
		else
		{
			System.Windows.MessageBox.Show("Please enter valid numeric values for width and height.", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
	}

	private void SecondImagePositionScale_Changed(object sender, RoutedEventArgs e)
	{
		if (_updatingControls || !_isInitialized)
		{
			return;
		}
		if (sender == SecondImageScaleSlider)
		{
			float num = (float)SecondImageScaleSlider.Value;
			int num2;
			int num3;
			int num4;
			int num5;
			if (_fixedSecondImageWidth > 0 && _fixedSecondImageHeight > 0)
			{
				num2 = (int)((float)_fixedSecondImageWidth * (_previousSecondImageScale / 100f));
				num3 = (int)((float)_fixedSecondImageHeight * (_previousSecondImageScale / 100f));
				num4 = (int)((float)_fixedSecondImageWidth * (num / 100f));
				num5 = (int)((float)_fixedSecondImageHeight * (num / 100f));
			}
			else
			{
				if (_originalSecondImageWidth <= 0 || _originalSecondImageHeight <= 0)
				{
					_previousSecondImageScale = num;
					SecondImagePositionXTextBox.Text = ((int)SecondImagePositionXSlider.Value).ToString();
					SecondImagePositionYTextBox.Text = ((int)SecondImagePositionYSlider.Value).ToString();
					SecondImageScaleTextBox.Text = ((int)SecondImageScaleSlider.Value).ToString();
					UpdateImageDimensionsDisplay();
					return;
				}
				num2 = (int)((float)_originalSecondImageWidth * (_previousSecondImageScale / 100f));
				num3 = (int)((float)_originalSecondImageHeight * (_previousSecondImageScale / 100f));
				num4 = (int)((float)_originalSecondImageWidth * (num / 100f));
				num5 = (int)((float)_originalSecondImageHeight * (num / 100f));
			}
			int num6 = num2 - num4;
			int num7 = num3 - num5;
			int num8 = (int)SecondImagePositionXSlider.Value;
			int num9 = (int)SecondImagePositionYSlider.Value;
			_updatingControls = true;
			SecondImagePositionXSlider.Value = num8 - num6 / 2;
			SecondImagePositionYSlider.Value = num9 - num7 / 2;
			_updatingControls = false;
			_previousSecondImageScale = num;
		}
		SecondImagePositionXTextBox.Text = ((int)SecondImagePositionXSlider.Value).ToString();
		SecondImagePositionYTextBox.Text = ((int)SecondImagePositionYSlider.Value).ToString();
		SecondImageScaleTextBox.Text = ((int)SecondImageScaleSlider.Value).ToString();
		UpdateImageDimensionsDisplay();
		if (_previewUpdateTimer != null)
		{
			_previewUpdateTimer.Stop();
			_previewUpdateTimer.Start();
		}
	}

	private void SecondImagePositionXTextBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (!_updatingControls && int.TryParse(SecondImagePositionXTextBox.Text, out var result))
		{
			result = Math.Max(-999, Math.Min(999, result));
			_updatingControls = true;
			SecondImagePositionXSlider.Value = result;
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void SecondImagePositionYTextBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (!_updatingControls && int.TryParse(SecondImagePositionYTextBox.Text, out var result))
		{
			result = Math.Max(-999, Math.Min(999, result));
			_updatingControls = true;
			SecondImagePositionYSlider.Value = result;
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void SecondImageScaleTextBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (_updatingControls || !float.TryParse(SecondImageScaleTextBox.Text, out var result))
		{
			return;
		}
		result = Math.Max(1f, Math.Min(2000f, result));
		float num = (float)SecondImageScaleSlider.Value;
		int num2;
		int num3;
		int num4;
		int num5;
		if (_fixedSecondImageWidth > 0 && _fixedSecondImageHeight > 0)
		{
			num2 = (int)((float)_fixedSecondImageWidth * (num / 100f));
			num3 = (int)((float)_fixedSecondImageHeight * (num / 100f));
			num4 = (int)((float)_fixedSecondImageWidth * (result / 100f));
			num5 = (int)((float)_fixedSecondImageHeight * (result / 100f));
		}
		else
		{
			if (_originalSecondImageWidth <= 0 || _originalSecondImageHeight <= 0)
			{
				_updatingControls = true;
				SecondImageScaleSlider.Value = result;
				_updatingControls = false;
				UpdateImageDimensionsDisplay();
				return;
			}
			num2 = (int)((float)_originalSecondImageWidth * (num / 100f));
			num3 = (int)((float)_originalSecondImageHeight * (num / 100f));
			num4 = (int)((float)_originalSecondImageWidth * (result / 100f));
			num5 = (int)((float)_originalSecondImageHeight * (result / 100f));
		}
		int num6 = num2 - num4;
		int num7 = num3 - num5;
		int num8 = (int)SecondImagePositionXSlider.Value;
		int num9 = (int)SecondImagePositionYSlider.Value;
		_updatingControls = true;
		SecondImageScaleSlider.Value = result;
		SecondImagePositionXSlider.Value = num8 - num6 / 2;
		SecondImagePositionYSlider.Value = num9 - num7 / 2;
		SecondImagePositionXTextBox.Text = ((int)SecondImagePositionXSlider.Value).ToString();
		SecondImagePositionYTextBox.Text = ((int)SecondImagePositionYSlider.Value).ToString();
		_previousSecondImageScale = result;
		_updatingControls = false;
		UpdateImageDimensionsDisplay();
		if (_previewUpdateTimer != null)
		{
			_previewUpdateTimer.Stop();
			_previewUpdateTimer.Start();
		}
	}

	private void SecondImageScaleQuickButton_Click(object sender, RoutedEventArgs e)
	{
		if (!(sender is System.Windows.Controls.Button { Tag: string tag }) || !float.TryParse(tag, out var result))
		{
			return;
		}
		float num = (float)SecondImageScaleSlider.Value;
		int num2;
		int num3;
		int num4;
		int num5;
		if (_fixedSecondImageWidth > 0 && _fixedSecondImageHeight > 0)
		{
			num2 = (int)((float)_fixedSecondImageWidth * (num / 100f));
			num3 = (int)((float)_fixedSecondImageHeight * (num / 100f));
			num4 = (int)((float)_fixedSecondImageWidth * (result / 100f));
			num5 = (int)((float)_fixedSecondImageHeight * (result / 100f));
		}
		else
		{
			if (_originalSecondImageWidth <= 0 || _originalSecondImageHeight <= 0)
			{
				_updatingControls = true;
				SecondImageScaleSlider.Value = result;
				SecondImageScaleTextBox.Text = result.ToString("0");
				_updatingControls = false;
				UpdateImageDimensionsDisplay();
				return;
			}
			num2 = (int)((float)_originalSecondImageWidth * (num / 100f));
			num3 = (int)((float)_originalSecondImageHeight * (num / 100f));
			num4 = (int)((float)_originalSecondImageWidth * (result / 100f));
			num5 = (int)((float)_originalSecondImageHeight * (result / 100f));
		}
		int num6 = num2 - num4;
		int num7 = num3 - num5;
		int num8 = (int)SecondImagePositionXSlider.Value;
		int num9 = (int)SecondImagePositionYSlider.Value;
		_updatingControls = true;
		SecondImageScaleSlider.Value = result;
		SecondImageScaleTextBox.Text = result.ToString("0");
		SecondImagePositionXSlider.Value = num8 - num6 / 2;
		SecondImagePositionYSlider.Value = num9 - num7 / 2;
		SecondImagePositionXTextBox.Text = ((int)SecondImagePositionXSlider.Value).ToString();
		SecondImagePositionYTextBox.Text = ((int)SecondImagePositionYSlider.Value).ToString();
		_previousSecondImageScale = result;
		_updatingControls = false;
		UpdateImageDimensionsDisplay();
		if (_previewUpdateTimer != null)
		{
			_previewUpdateTimer.Stop();
			_previewUpdateTimer.Start();
		}
	}

	private void ThirdImageWidthUp_Click(object sender, RoutedEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		if (int.TryParse(ThirdImageWidthTextBox.Text, out var result))
		{
			int num2 = result + num;
			if (num2 > 0)
			{
				ThirdImageWidthTextBox.Text = num2.ToString();
				if (_previewUpdateTimer != null)
				{
					_previewUpdateTimer.Stop();
					_previewUpdateTimer.Start();
				}
			}
		}
		else
		{
			ThirdImageWidthTextBox.Text = "1";
		}
	}

	private void ThirdImageWidthDown_Click(object sender, RoutedEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		if (int.TryParse(ThirdImageWidthTextBox.Text, out var result))
		{
			int num2 = result - num;
			if (num2 > 0)
			{
				ThirdImageWidthTextBox.Text = num2.ToString();
				if (_previewUpdateTimer != null)
				{
					_previewUpdateTimer.Stop();
					_previewUpdateTimer.Start();
				}
			}
		}
		else
		{
			ThirdImageWidthTextBox.Text = "1";
		}
	}

	private void ThirdImageHeightUp_Click(object sender, RoutedEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		if (int.TryParse(ThirdImageHeightTextBox.Text, out var result))
		{
			int num2 = result + num;
			if (num2 > 0)
			{
				ThirdImageHeightTextBox.Text = num2.ToString();
				if (_previewUpdateTimer != null)
				{
					_previewUpdateTimer.Stop();
					_previewUpdateTimer.Start();
				}
			}
		}
		else
		{
			ThirdImageHeightTextBox.Text = "1";
		}
	}

	private void ThirdImageHeightDown_Click(object sender, RoutedEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		if (int.TryParse(ThirdImageHeightTextBox.Text, out var result))
		{
			int num2 = result - num;
			if (num2 > 0)
			{
				ThirdImageHeightTextBox.Text = num2.ToString();
				if (_previewUpdateTimer != null)
				{
					_previewUpdateTimer.Stop();
					_previewUpdateTimer.Start();
				}
			}
		}
		else
		{
			ThirdImageHeightTextBox.Text = "1";
		}
	}

	private void SetThirdImageSize_Click(object sender, RoutedEventArgs e)
	{
		if (int.TryParse(ThirdImageWidthTextBox.Text, out var result) && int.TryParse(ThirdImageHeightTextBox.Text, out var result2))
		{
			if (result > 0 && result2 > 0)
			{
				float num = (float)ThirdImageScaleSlider.Value;
				int num2;
				int num3;
				if (_fixedThirdImageWidth > 0 && _fixedThirdImageHeight > 0)
				{
					num2 = (int)((float)_fixedThirdImageWidth * (num / 100f));
					num3 = (int)((float)_fixedThirdImageHeight * (num / 100f));
				}
				else if (_originalThirdImageWidth > 0 && _originalThirdImageHeight > 0)
				{
					num2 = (int)((float)_originalThirdImageWidth * (num / 100f));
					num3 = (int)((float)_originalThirdImageHeight * (num / 100f));
				}
				else
				{
					num2 = result;
					num3 = result2;
				}
				int num4 = num2 - result;
				int num5 = num3 - result2;
				int num6 = (int)ThirdImagePositionXSlider.Value;
				int num7 = (int)ThirdImagePositionYSlider.Value;
				_previousThirdImageWidth = _fixedThirdImageWidth;
				_previousThirdImageHeight = _fixedThirdImageHeight;
				_fixedThirdImageWidth = result;
				_fixedThirdImageHeight = result2;
				_updatingControls = true;
				ThirdImageScaleSlider.Value = 100.0;
				ThirdImageScaleTextBox.Text = "100";
				ThirdImagePositionXSlider.Value = num6 - num4 / 2;
				ThirdImagePositionYSlider.Value = num7 - num5 / 2;
				ThirdImagePositionXTextBox.Text = ((int)ThirdImagePositionXSlider.Value).ToString();
				ThirdImagePositionYTextBox.Text = ((int)ThirdImagePositionYSlider.Value).ToString();
				_previousThirdImageScale = 100f;
				_updatingControls = false;
				if ((!string.IsNullOrEmpty(_currentInputImagePath) && File.Exists(_currentInputImagePath)) || (!string.IsNullOrEmpty(_currentSecondImagePath) && File.Exists(_currentSecondImagePath)) || (!string.IsNullOrEmpty(_currentThirdImagePath) && File.Exists(_currentThirdImagePath)))
				{
					UpdatePreview();
					UpdateImageDimensionsDisplay();
				}
			}
			else
			{
				System.Windows.MessageBox.Show("Width and height must be greater than 0.", "Invalid Size", MessageBoxButton.OK, MessageBoxImage.Exclamation);
			}
		}
		else
		{
			System.Windows.MessageBox.Show("Please enter valid numeric values for width and height.", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Exclamation);
		}
	}

	private void ThirdImagePositionScale_Changed(object sender, RoutedEventArgs e)
	{
		if (_updatingControls || !_isInitialized)
		{
			return;
		}
		if (sender == ThirdImageScaleSlider)
		{
			float num = (float)ThirdImageScaleSlider.Value;
			int num2;
			int num3;
			int num4;
			int num5;
			if (_fixedThirdImageWidth > 0 && _fixedThirdImageHeight > 0)
			{
				num2 = (int)((float)_fixedThirdImageWidth * (_previousThirdImageScale / 100f));
				num3 = (int)((float)_fixedThirdImageHeight * (_previousThirdImageScale / 100f));
				num4 = (int)((float)_fixedThirdImageWidth * (num / 100f));
				num5 = (int)((float)_fixedThirdImageHeight * (num / 100f));
			}
			else
			{
				if (_originalThirdImageWidth <= 0 || _originalThirdImageHeight <= 0)
				{
					_previousThirdImageScale = num;
					ThirdImagePositionXTextBox.Text = ((int)ThirdImagePositionXSlider.Value).ToString();
					ThirdImagePositionYTextBox.Text = ((int)ThirdImagePositionYSlider.Value).ToString();
					ThirdImageScaleTextBox.Text = ((int)ThirdImageScaleSlider.Value).ToString();
					UpdateImageDimensionsDisplay();
					return;
				}
				num2 = (int)((float)_originalThirdImageWidth * (_previousThirdImageScale / 100f));
				num3 = (int)((float)_originalThirdImageHeight * (_previousThirdImageScale / 100f));
				num4 = (int)((float)_originalThirdImageWidth * (num / 100f));
				num5 = (int)((float)_originalThirdImageHeight * (num / 100f));
			}
			int num6 = num2 - num4;
			int num7 = num3 - num5;
			int num8 = (int)ThirdImagePositionXSlider.Value;
			int num9 = (int)ThirdImagePositionYSlider.Value;
			_updatingControls = true;
			ThirdImagePositionXSlider.Value = num8 - num6 / 2;
			ThirdImagePositionYSlider.Value = num9 - num7 / 2;
			_updatingControls = false;
			_previousThirdImageScale = num;
		}
		ThirdImagePositionXTextBox.Text = ((int)ThirdImagePositionXSlider.Value).ToString();
		ThirdImagePositionYTextBox.Text = ((int)ThirdImagePositionYSlider.Value).ToString();
		ThirdImageScaleTextBox.Text = ((int)ThirdImageScaleSlider.Value).ToString();
		UpdateImageDimensionsDisplay();
		if (_previewUpdateTimer != null)
		{
			_previewUpdateTimer.Stop();
			_previewUpdateTimer.Start();
		}
	}

	private void ThirdImagePositionXTextBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (!_updatingControls && int.TryParse(ThirdImagePositionXTextBox.Text, out var result))
		{
			result = Math.Max(-999, Math.Min(999, result));
			_updatingControls = true;
			ThirdImagePositionXSlider.Value = result;
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void ThirdImagePositionYTextBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (!_updatingControls && int.TryParse(ThirdImagePositionYTextBox.Text, out var result))
		{
			result = Math.Max(-999, Math.Min(999, result));
			_updatingControls = true;
			ThirdImagePositionYSlider.Value = result;
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void ThirdImageScaleTextBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (_updatingControls || !float.TryParse(ThirdImageScaleTextBox.Text, out var result))
		{
			return;
		}
		result = Math.Max(1f, Math.Min(2000f, result));
		float num = (float)ThirdImageScaleSlider.Value;
		int num2;
		int num3;
		int num4;
		int num5;
		if (_fixedThirdImageWidth > 0 && _fixedThirdImageHeight > 0)
		{
			num2 = (int)((float)_fixedThirdImageWidth * (num / 100f));
			num3 = (int)((float)_fixedThirdImageHeight * (num / 100f));
			num4 = (int)((float)_fixedThirdImageWidth * (result / 100f));
			num5 = (int)((float)_fixedThirdImageHeight * (result / 100f));
		}
		else
		{
			if (_originalThirdImageWidth <= 0 || _originalThirdImageHeight <= 0)
			{
				_updatingControls = true;
				ThirdImageScaleSlider.Value = result;
				_updatingControls = false;
				UpdateImageDimensionsDisplay();
				return;
			}
			num2 = (int)((float)_originalThirdImageWidth * (num / 100f));
			num3 = (int)((float)_originalThirdImageHeight * (num / 100f));
			num4 = (int)((float)_originalThirdImageWidth * (result / 100f));
			num5 = (int)((float)_originalThirdImageHeight * (result / 100f));
		}
		int num6 = num2 - num4;
		int num7 = num3 - num5;
		int num8 = (int)ThirdImagePositionXSlider.Value;
		int num9 = (int)ThirdImagePositionYSlider.Value;
		_updatingControls = true;
		ThirdImageScaleSlider.Value = result;
		ThirdImagePositionXSlider.Value = num8 - num6 / 2;
		ThirdImagePositionYSlider.Value = num9 - num7 / 2;
		ThirdImagePositionXTextBox.Text = ((int)ThirdImagePositionXSlider.Value).ToString();
		ThirdImagePositionYTextBox.Text = ((int)ThirdImagePositionYSlider.Value).ToString();
		_previousThirdImageScale = result;
		_updatingControls = false;
		UpdateImageDimensionsDisplay();
		if (_previewUpdateTimer != null)
		{
			_previewUpdateTimer.Stop();
			_previewUpdateTimer.Start();
		}
	}

	private void ThirdImageScaleQuickButton_Click(object sender, RoutedEventArgs e)
	{
		if (!(sender is System.Windows.Controls.Button { Tag: string tag }) || !float.TryParse(tag, out var result))
		{
			return;
		}
		float num = (float)ThirdImageScaleSlider.Value;
		int num2;
		int num3;
		int num4;
		int num5;
		if (_fixedThirdImageWidth > 0 && _fixedThirdImageHeight > 0)
		{
			num2 = (int)((float)_fixedThirdImageWidth * (num / 100f));
			num3 = (int)((float)_fixedThirdImageHeight * (num / 100f));
			num4 = (int)((float)_fixedThirdImageWidth * (result / 100f));
			num5 = (int)((float)_fixedThirdImageHeight * (result / 100f));
		}
		else
		{
			if (_originalThirdImageWidth <= 0 || _originalThirdImageHeight <= 0)
			{
				_updatingControls = true;
				ThirdImageScaleSlider.Value = result;
				ThirdImageScaleTextBox.Text = result.ToString("0");
				_updatingControls = false;
				UpdateImageDimensionsDisplay();
				return;
			}
			num2 = (int)((float)_originalThirdImageWidth * (num / 100f));
			num3 = (int)((float)_originalThirdImageHeight * (num / 100f));
			num4 = (int)((float)_originalThirdImageWidth * (result / 100f));
			num5 = (int)((float)_originalThirdImageHeight * (result / 100f));
		}
		int num6 = num2 - num4;
		int num7 = num3 - num5;
		int num8 = (int)ThirdImagePositionXSlider.Value;
		int num9 = (int)ThirdImagePositionYSlider.Value;
		_updatingControls = true;
		ThirdImageScaleSlider.Value = result;
		ThirdImageScaleTextBox.Text = result.ToString("0");
		ThirdImagePositionXSlider.Value = num8 - num6 / 2;
		ThirdImagePositionYSlider.Value = num9 - num7 / 2;
		ThirdImagePositionXTextBox.Text = ((int)ThirdImagePositionXSlider.Value).ToString();
		ThirdImagePositionYTextBox.Text = ((int)ThirdImagePositionYSlider.Value).ToString();
		_previousThirdImageScale = result;
		_updatingControls = false;
		UpdateImageDimensionsDisplay();
		if (_previewUpdateTimer != null)
		{
			_previewUpdateTimer.Stop();
			_previewUpdateTimer.Start();
		}
	}

	private void PositionXUp_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "X";
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		int num2 = (int)PositionXSlider.Value + num;
		if ((double)num2 <= PositionXSlider.Maximum)
		{
			_updatingControls = true;
			PositionXSlider.Value = num2;
			PositionXTextBox.Text = num2.ToString();
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void PositionXDown_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "X";
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		int num2 = (int)PositionXSlider.Value - num;
		if ((double)num2 >= PositionXSlider.Minimum)
		{
			_updatingControls = true;
			PositionXSlider.Value = num2;
			PositionXTextBox.Text = num2.ToString();
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void PositionYUp_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "Y";
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		int num2 = (int)PositionYSlider.Value + num;
		if ((double)num2 <= PositionYSlider.Maximum)
		{
			_updatingControls = true;
			PositionYSlider.Value = num2;
			PositionYTextBox.Text = num2.ToString();
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void PositionYDown_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "Y";
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		int num2 = (int)PositionYSlider.Value - num;
		if ((double)num2 >= PositionYSlider.Minimum)
		{
			_updatingControls = true;
			PositionYSlider.Value = num2;
			PositionYTextBox.Text = num2.ToString();
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void ScaleUp_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "Scale";
		float num = ((((int)Keyboard.Modifiers & 2) != 0) ? 10f : 1f);
		float num2 = (float)ScaleSlider.Value + num;
		if (!((double)num2 <= ScaleSlider.Maximum))
		{
			return;
		}
		float num3 = (float)ScaleSlider.Value;
		int num4;
		int num5;
		int num6;
		int num7;
		if (_fixedImageWidth > 0 && _fixedImageHeight > 0)
		{
			num4 = (int)((float)_fixedImageWidth * (num3 / 100f));
			num5 = (int)((float)_fixedImageHeight * (num3 / 100f));
			num6 = (int)((float)_fixedImageWidth * (num2 / 100f));
			num7 = (int)((float)_fixedImageHeight * (num2 / 100f));
		}
		else
		{
			if (_originalImageWidth <= 0 || _originalImageHeight <= 0)
			{
				_updatingControls = true;
				ScaleSlider.Value = num2;
				ScaleTextBox.Text = ((int)num2).ToString();
				_updatingControls = false;
				return;
			}
			num4 = (int)((float)_originalImageWidth * (num3 / 100f));
			num5 = (int)((float)_originalImageHeight * (num3 / 100f));
			num6 = (int)((float)_originalImageWidth * (num2 / 100f));
			num7 = (int)((float)_originalImageHeight * (num2 / 100f));
		}
		int num8 = num4 - num6;
		int num9 = num5 - num7;
		int num10 = (int)PositionXSlider.Value;
		int num11 = (int)PositionYSlider.Value;
		_updatingControls = true;
		ScaleSlider.Value = num2;
		ScaleTextBox.Text = ((int)num2).ToString();
		PositionXSlider.Value = num10 - num8 / 2;
		PositionYSlider.Value = num11 - num9 / 2;
		PositionXTextBox.Text = ((int)PositionXSlider.Value).ToString();
		PositionYTextBox.Text = ((int)PositionYSlider.Value).ToString();
		_previousImageScale = num2;
		_updatingControls = false;
		UpdateImageDimensionsDisplay();
		if (_previewUpdateTimer != null)
		{
			_previewUpdateTimer.Stop();
			_previewUpdateTimer.Start();
		}
	}

	private void ScaleDown_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "Scale";
		float num = ((((int)Keyboard.Modifiers & 2) != 0) ? 10f : 1f);
		float num2 = (float)ScaleSlider.Value - num;
		if (!((double)num2 >= ScaleSlider.Minimum))
		{
			return;
		}
		float num3 = (float)ScaleSlider.Value;
		int num4;
		int num5;
		int num6;
		int num7;
		if (_fixedImageWidth > 0 && _fixedImageHeight > 0)
		{
			num4 = (int)((float)_fixedImageWidth * (num3 / 100f));
			num5 = (int)((float)_fixedImageHeight * (num3 / 100f));
			num6 = (int)((float)_fixedImageWidth * (num2 / 100f));
			num7 = (int)((float)_fixedImageHeight * (num2 / 100f));
		}
		else
		{
			if (_originalImageWidth <= 0 || _originalImageHeight <= 0)
			{
				_updatingControls = true;
				ScaleSlider.Value = num2;
				ScaleTextBox.Text = ((int)num2).ToString();
				_updatingControls = false;
				return;
			}
			num4 = (int)((float)_originalImageWidth * (num3 / 100f));
			num5 = (int)((float)_originalImageHeight * (num3 / 100f));
			num6 = (int)((float)_originalImageWidth * (num2 / 100f));
			num7 = (int)((float)_originalImageHeight * (num2 / 100f));
		}
		int num8 = num4 - num6;
		int num9 = num5 - num7;
		int num10 = (int)PositionXSlider.Value;
		int num11 = (int)PositionYSlider.Value;
		_updatingControls = true;
		ScaleSlider.Value = num2;
		ScaleTextBox.Text = ((int)num2).ToString();
		PositionXSlider.Value = num10 - num8 / 2;
		PositionYSlider.Value = num11 - num9 / 2;
		PositionXTextBox.Text = ((int)PositionXSlider.Value).ToString();
		PositionYTextBox.Text = ((int)PositionYSlider.Value).ToString();
		_previousImageScale = num2;
		_updatingControls = false;
		UpdateImageDimensionsDisplay();
		if (_previewUpdateTimer != null)
		{
			_previewUpdateTimer.Stop();
			_previewUpdateTimer.Start();
		}
	}

	private void SecondImagePositionXUp_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "SecondX";
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		int num2 = (int)SecondImagePositionXSlider.Value + num;
		if ((double)num2 <= SecondImagePositionXSlider.Maximum)
		{
			_updatingControls = true;
			SecondImagePositionXSlider.Value = num2;
			SecondImagePositionXTextBox.Text = num2.ToString();
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void SecondImagePositionXDown_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "SecondX";
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		int num2 = (int)SecondImagePositionXSlider.Value - num;
		if ((double)num2 >= SecondImagePositionXSlider.Minimum)
		{
			_updatingControls = true;
			SecondImagePositionXSlider.Value = num2;
			SecondImagePositionXTextBox.Text = num2.ToString();
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void SecondImagePositionYUp_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "SecondY";
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		int num2 = (int)SecondImagePositionYSlider.Value + num;
		if ((double)num2 <= SecondImagePositionYSlider.Maximum)
		{
			_updatingControls = true;
			SecondImagePositionYSlider.Value = num2;
			SecondImagePositionYTextBox.Text = num2.ToString();
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void SecondImagePositionYDown_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "SecondY";
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		int num2 = (int)SecondImagePositionYSlider.Value - num;
		if ((double)num2 >= SecondImagePositionYSlider.Minimum)
		{
			_updatingControls = true;
			SecondImagePositionYSlider.Value = num2;
			SecondImagePositionYTextBox.Text = num2.ToString();
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void SecondImageScaleUp_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "SecondScale";
		float num = ((((int)Keyboard.Modifiers & 2) != 0) ? 10f : 1f);
		float num2 = (float)SecondImageScaleSlider.Value + num;
		if (!((double)num2 <= SecondImageScaleSlider.Maximum))
		{
			return;
		}
		float num3 = (float)SecondImageScaleSlider.Value;
		int num4;
		int num5;
		int num6;
		int num7;
		if (_fixedSecondImageWidth > 0 && _fixedSecondImageHeight > 0)
		{
			num4 = (int)((float)_fixedSecondImageWidth * (num3 / 100f));
			num5 = (int)((float)_fixedSecondImageHeight * (num3 / 100f));
			num6 = (int)((float)_fixedSecondImageWidth * (num2 / 100f));
			num7 = (int)((float)_fixedSecondImageHeight * (num2 / 100f));
		}
		else
		{
			if (_originalSecondImageWidth <= 0 || _originalSecondImageHeight <= 0)
			{
				_updatingControls = true;
				SecondImageScaleSlider.Value = num2;
				SecondImageScaleTextBox.Text = ((int)num2).ToString();
				_updatingControls = false;
				return;
			}
			num4 = (int)((float)_originalSecondImageWidth * (num3 / 100f));
			num5 = (int)((float)_originalSecondImageHeight * (num3 / 100f));
			num6 = (int)((float)_originalSecondImageWidth * (num2 / 100f));
			num7 = (int)((float)_originalSecondImageHeight * (num2 / 100f));
		}
		int num8 = num4 - num6;
		int num9 = num5 - num7;
		int num10 = (int)SecondImagePositionXSlider.Value;
		int num11 = (int)SecondImagePositionYSlider.Value;
		_updatingControls = true;
		SecondImageScaleSlider.Value = num2;
		SecondImageScaleTextBox.Text = ((int)num2).ToString();
		SecondImagePositionXSlider.Value = num10 - num8 / 2;
		SecondImagePositionYSlider.Value = num11 - num9 / 2;
		SecondImagePositionXTextBox.Text = ((int)SecondImagePositionXSlider.Value).ToString();
		SecondImagePositionYTextBox.Text = ((int)SecondImagePositionYSlider.Value).ToString();
		_previousSecondImageScale = num2;
		_updatingControls = false;
		if (_previewUpdateTimer != null)
		{
			_previewUpdateTimer.Stop();
			_previewUpdateTimer.Start();
		}
	}

	private void SecondImageScaleDown_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "SecondScale";
		float num = ((((int)Keyboard.Modifiers & 2) != 0) ? 10f : 1f);
		float num2 = (float)SecondImageScaleSlider.Value - num;
		if (!((double)num2 >= SecondImageScaleSlider.Minimum))
		{
			return;
		}
		float num3 = (float)SecondImageScaleSlider.Value;
		int num4;
		int num5;
		int num6;
		int num7;
		if (_fixedSecondImageWidth > 0 && _fixedSecondImageHeight > 0)
		{
			num4 = (int)((float)_fixedSecondImageWidth * (num3 / 100f));
			num5 = (int)((float)_fixedSecondImageHeight * (num3 / 100f));
			num6 = (int)((float)_fixedSecondImageWidth * (num2 / 100f));
			num7 = (int)((float)_fixedSecondImageHeight * (num2 / 100f));
		}
		else
		{
			if (_originalSecondImageWidth <= 0 || _originalSecondImageHeight <= 0)
			{
				_updatingControls = true;
				SecondImageScaleSlider.Value = num2;
				SecondImageScaleTextBox.Text = ((int)num2).ToString();
				_updatingControls = false;
				return;
			}
			num4 = (int)((float)_originalSecondImageWidth * (num3 / 100f));
			num5 = (int)((float)_originalSecondImageHeight * (num3 / 100f));
			num6 = (int)((float)_originalSecondImageWidth * (num2 / 100f));
			num7 = (int)((float)_originalSecondImageHeight * (num2 / 100f));
		}
		int num8 = num4 - num6;
		int num9 = num5 - num7;
		int num10 = (int)SecondImagePositionXSlider.Value;
		int num11 = (int)SecondImagePositionYSlider.Value;
		_updatingControls = true;
		SecondImageScaleSlider.Value = num2;
		SecondImageScaleTextBox.Text = ((int)num2).ToString();
		SecondImagePositionXSlider.Value = num10 - num8 / 2;
		SecondImagePositionYSlider.Value = num11 - num9 / 2;
		SecondImagePositionXTextBox.Text = ((int)SecondImagePositionXSlider.Value).ToString();
		SecondImagePositionYTextBox.Text = ((int)SecondImagePositionYSlider.Value).ToString();
		_previousSecondImageScale = num2;
		_updatingControls = false;
		if (_previewUpdateTimer != null)
		{
			_previewUpdateTimer.Stop();
			_previewUpdateTimer.Start();
		}
	}

	private void ThirdImagePositionXUp_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "ThirdX";
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		int num2 = (int)ThirdImagePositionXSlider.Value + num;
		if ((double)num2 <= ThirdImagePositionXSlider.Maximum)
		{
			_updatingControls = true;
			ThirdImagePositionXSlider.Value = num2;
			ThirdImagePositionXTextBox.Text = num2.ToString();
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void ThirdImagePositionXDown_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "ThirdX";
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		int num2 = (int)ThirdImagePositionXSlider.Value - num;
		if ((double)num2 >= ThirdImagePositionXSlider.Minimum)
		{
			_updatingControls = true;
			ThirdImagePositionXSlider.Value = num2;
			ThirdImagePositionXTextBox.Text = num2.ToString();
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void ThirdImagePositionYUp_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "ThirdY";
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		int num2 = (int)ThirdImagePositionYSlider.Value + num;
		if ((double)num2 <= ThirdImagePositionYSlider.Maximum)
		{
			_updatingControls = true;
			ThirdImagePositionYSlider.Value = num2;
			ThirdImagePositionYTextBox.Text = num2.ToString();
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void ThirdImagePositionYDown_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "ThirdY";
		int num = ((((int)Keyboard.Modifiers & 2) == 0) ? 1 : 10);
		int num2 = (int)ThirdImagePositionYSlider.Value - num;
		if ((double)num2 >= ThirdImagePositionYSlider.Minimum)
		{
			_updatingControls = true;
			ThirdImagePositionYSlider.Value = num2;
			ThirdImagePositionYTextBox.Text = num2.ToString();
			_updatingControls = false;
			if (_previewUpdateTimer != null)
			{
				_previewUpdateTimer.Stop();
				_previewUpdateTimer.Start();
			}
		}
	}

	private void ThirdImageScaleUp_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "ThirdScale";
		float num = ((((int)Keyboard.Modifiers & 2) != 0) ? 10f : 1f);
		float num2 = (float)ThirdImageScaleSlider.Value + num;
		if (!((double)num2 <= ThirdImageScaleSlider.Maximum))
		{
			return;
		}
		float num3 = (float)ThirdImageScaleSlider.Value;
		int num4;
		int num5;
		int num6;
		int num7;
		if (_fixedThirdImageWidth > 0 && _fixedThirdImageHeight > 0)
		{
			num4 = (int)((float)_fixedThirdImageWidth * (num3 / 100f));
			num5 = (int)((float)_fixedThirdImageHeight * (num3 / 100f));
			num6 = (int)((float)_fixedThirdImageWidth * (num2 / 100f));
			num7 = (int)((float)_fixedThirdImageHeight * (num2 / 100f));
		}
		else
		{
			if (_originalThirdImageWidth <= 0 || _originalThirdImageHeight <= 0)
			{
				_updatingControls = true;
				ThirdImageScaleSlider.Value = num2;
				ThirdImageScaleTextBox.Text = ((int)num2).ToString();
				_updatingControls = false;
				return;
			}
			num4 = (int)((float)_originalThirdImageWidth * (num3 / 100f));
			num5 = (int)((float)_originalThirdImageHeight * (num3 / 100f));
			num6 = (int)((float)_originalThirdImageWidth * (num2 / 100f));
			num7 = (int)((float)_originalThirdImageHeight * (num2 / 100f));
		}
		int num8 = num4 - num6;
		int num9 = num5 - num7;
		int num10 = (int)ThirdImagePositionXSlider.Value;
		int num11 = (int)ThirdImagePositionYSlider.Value;
		_updatingControls = true;
		ThirdImageScaleSlider.Value = num2;
		ThirdImageScaleTextBox.Text = ((int)num2).ToString();
		ThirdImagePositionXSlider.Value = num10 - num8 / 2;
		ThirdImagePositionYSlider.Value = num11 - num9 / 2;
		ThirdImagePositionXTextBox.Text = ((int)ThirdImagePositionXSlider.Value).ToString();
		ThirdImagePositionYTextBox.Text = ((int)ThirdImagePositionYSlider.Value).ToString();
		_previousThirdImageScale = num2;
		_updatingControls = false;
		if (_previewUpdateTimer != null)
		{
			_previewUpdateTimer.Stop();
			_previewUpdateTimer.Start();
		}
	}

	private void ThirdImageScaleDown_Click(object sender, RoutedEventArgs e)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_lastClickedArrowButton = "ThirdScale";
		float num = ((((int)Keyboard.Modifiers & 2) != 0) ? 10f : 1f);
		float num2 = (float)ThirdImageScaleSlider.Value - num;
		if (!((double)num2 >= ThirdImageScaleSlider.Minimum))
		{
			return;
		}
		float num3 = (float)ThirdImageScaleSlider.Value;
		int num4;
		int num5;
		int num6;
		int num7;
		if (_fixedThirdImageWidth > 0 && _fixedThirdImageHeight > 0)
		{
			num4 = (int)((float)_fixedThirdImageWidth * (num3 / 100f));
			num5 = (int)((float)_fixedThirdImageHeight * (num3 / 100f));
			num6 = (int)((float)_fixedThirdImageWidth * (num2 / 100f));
			num7 = (int)((float)_fixedThirdImageHeight * (num2 / 100f));
		}
		else
		{
			if (_originalThirdImageWidth <= 0 || _originalThirdImageHeight <= 0)
			{
				_updatingControls = true;
				ThirdImageScaleSlider.Value = num2;
				ThirdImageScaleTextBox.Text = ((int)num2).ToString();
				_updatingControls = false;
				return;
			}
			num4 = (int)((float)_originalThirdImageWidth * (num3 / 100f));
			num5 = (int)((float)_originalThirdImageHeight * (num3 / 100f));
			num6 = (int)((float)_originalThirdImageWidth * (num2 / 100f));
			num7 = (int)((float)_originalThirdImageHeight * (num2 / 100f));
		}
		int num8 = num4 - num6;
		int num9 = num5 - num7;
		int num10 = (int)ThirdImagePositionXSlider.Value;
		int num11 = (int)ThirdImagePositionYSlider.Value;
		_updatingControls = true;
		ThirdImageScaleSlider.Value = num2;
		ThirdImageScaleTextBox.Text = ((int)num2).ToString();
		ThirdImagePositionXSlider.Value = num10 - num8 / 2;
		ThirdImagePositionYSlider.Value = num11 - num9 / 2;
		ThirdImagePositionXTextBox.Text = ((int)ThirdImagePositionXSlider.Value).ToString();
		ThirdImagePositionYTextBox.Text = ((int)ThirdImagePositionYSlider.Value).ToString();
		_previousThirdImageScale = num2;
		_updatingControls = false;
		if (_previewUpdateTimer != null)
		{
			_previewUpdateTimer.Stop();
			_previewUpdateTimer.Start();
		}
	}

	private void MainWindow_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
	{
	}

	private void MainWindow_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Invalid comparison between Unknown and I4
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Invalid comparison between Unknown and I4
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Invalid comparison between Unknown and I4
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Expected I4, but got Unknown
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Invalid comparison between Unknown and I4
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Invalid comparison between Unknown and I4
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Invalid comparison between Unknown and I4
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Invalid comparison between Unknown and I4
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Invalid comparison between Unknown and I4
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_018f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Invalid comparison between Unknown and I4
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0182: Invalid comparison between Unknown and I4
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Invalid comparison between Unknown and I4
		if ((int)Keyboard.Modifiers == 2)
		{
			Key key = e.Key;
			if (1 == 0)
			{
			}
			string text = ((int)key - 90) switch
			{
				0 => "F1", 
				1 => "F2", 
				2 => "F3", 
				3 => "F4", 
				4 => "F5", 
				5 => "F6", 
				6 => "F7", 
				7 => "F8", 
				8 => "F9", 
				9 => "F10", 
				10 => "F11", 
				11 => "F12", 
				_ => null, 
			};
			if (1 == 0)
			{
			}
			string text2 = text;
			if (text2 != null && _steamDeckMappings.TryGetValue(text2, out string value) && !string.IsNullOrEmpty(value) && File.Exists(value))
			{
				LoadProfileFromFile(value);
				e.Handled = true;
				return;
			}
		}
		if ((int)e.Key != 24 && (int)e.Key != 26 && (int)e.Key != 141 && (int)e.Key != 85 && (int)e.Key != 143 && (int)e.Key != 87)
		{
			return;
		}
		bool flag = (int)e.Key == 24 || (int)e.Key == 141 || (int)e.Key == 85;
		bool flag2 = ((int)Keyboard.Modifiers & 2) > 0;
		int num = ((!flag2) ? 1 : 10);
		double num2 = (flag2 ? 10.0 : 1.0);
		IInputElement focusedElement = Keyboard.FocusedElement;
		if (focusedElement is System.Windows.Controls.TextBox textBox)
		{
			if (textBox == Layout1PathTextBox || textBox == InputFolderTextBox || textBox == OutputFolderTextBox)
			{
				return;
			}
			bool flag3 = textBox == ImageWidthTextBox || textBox == ImageHeightTextBox || textBox == ScaleTextBox || textBox == SecondImageWidthTextBox || textBox == SecondImageHeightTextBox || textBox == SecondImageScaleTextBox || textBox == ThirdImageWidthTextBox || textBox == ThirdImageHeightTextBox || textBox == ThirdImageScaleTextBox;
			string text3 = textBox.Text ?? "";
			if (int.TryParse(text3, out var result))
			{
				int num3 = (flag ? (result + num) : (result - num));
				if (flag3 && num3 < 0)
				{
					num3 = 0;
				}
				textBox.Text = num3.ToString();
				e.Handled = true;
				return;
			}
			if (double.TryParse(text3, out var result2))
			{
				double num4 = (flag ? (result2 + num2) : (result2 - num2));
				if (flag3 && num4 < 0.0)
				{
					num4 = 0.0;
				}
				if (num4 == Math.Floor(num4))
				{
					textBox.Text = ((int)num4).ToString();
				}
				else
				{
					textBox.Text = num4.ToString("F1");
				}
				e.Handled = true;
				return;
			}
			if (string.IsNullOrWhiteSpace(text3))
			{
				textBox.Text = (flag ? "1" : "0");
				textBox.SelectAll();
				e.Handled = true;
				return;
			}
		}
		if (string.IsNullOrEmpty(_lastClickedArrowButton))
		{
			return;
		}
		switch (_lastClickedArrowButton)
		{
		case "X":
			if (flag)
			{
				PositionXUp_Click(sender, e);
			}
			else
			{
				PositionXDown_Click(sender, e);
			}
			e.Handled = true;
			break;
		case "Y":
			if (flag)
			{
				PositionYUp_Click(sender, e);
			}
			else
			{
				PositionYDown_Click(sender, e);
			}
			e.Handled = true;
			break;
		case "Scale":
			if (flag)
			{
				ScaleUp_Click(sender, e);
			}
			else
			{
				ScaleDown_Click(sender, e);
			}
			e.Handled = true;
			break;
		case "SecondX":
			if (flag)
			{
				SecondImagePositionXUp_Click(sender, e);
			}
			else
			{
				SecondImagePositionXDown_Click(sender, e);
			}
			e.Handled = true;
			break;
		case "SecondY":
			if (flag)
			{
				SecondImagePositionYUp_Click(sender, e);
			}
			else
			{
				SecondImagePositionYDown_Click(sender, e);
			}
			e.Handled = true;
			break;
		case "SecondScale":
			if (flag)
			{
				SecondImageScaleUp_Click(sender, e);
			}
			else
			{
				SecondImageScaleDown_Click(sender, e);
			}
			e.Handled = true;
			break;
		case "ThirdX":
			if (flag)
			{
				ThirdImagePositionXUp_Click(sender, e);
			}
			else
			{
				ThirdImagePositionXDown_Click(sender, e);
			}
			e.Handled = true;
			break;
		case "ThirdY":
			if (flag)
			{
				ThirdImagePositionYUp_Click(sender, e);
			}
			else
			{
				ThirdImagePositionYDown_Click(sender, e);
			}
			e.Handled = true;
			break;
		case "ThirdScale":
			if (flag)
			{
				ThirdImageScaleUp_Click(sender, e);
			}
			else
			{
				ThirdImageScaleDown_Click(sender, e);
			}
			e.Handled = true;
			break;
		}
	}

	private void SetupSliderMouseWheelHandlers()
	{
		PositionXSlider.PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e)
		{
			HandleSliderMouseWheel(sender, e, "X");
		};
		PositionYSlider.PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e)
		{
			HandleSliderMouseWheel(sender, e, "Y");
		};
		ScaleSlider.PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e)
		{
			HandleSliderMouseWheel(sender, e, "Scale");
		};
		SecondImagePositionXSlider.PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e)
		{
			HandleSliderMouseWheel(sender, e, "SecondX");
		};
		SecondImagePositionYSlider.PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e)
		{
			HandleSliderMouseWheel(sender, e, "SecondY");
		};
		SecondImageScaleSlider.PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e)
		{
			HandleSliderMouseWheel(sender, e, "SecondScale");
		};
		ThirdImagePositionXSlider.PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e)
		{
			HandleSliderMouseWheel(sender, e, "ThirdX");
		};
		ThirdImagePositionYSlider.PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e)
		{
			HandleSliderMouseWheel(sender, e, "ThirdY");
		};
		ThirdImageScaleSlider.PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e)
		{
			HandleSliderMouseWheel(sender, e, "ThirdScale");
		};
		PositionXSlider.PreviewMouseDown += delegate
		{
			_lastClickedSlider = "X";
		};
		PositionYSlider.PreviewMouseDown += delegate
		{
			_lastClickedSlider = "Y";
		};
		ScaleSlider.PreviewMouseDown += delegate
		{
			_lastClickedSlider = "Scale";
		};
		SecondImagePositionXSlider.PreviewMouseDown += delegate
		{
			_lastClickedSlider = "SecondX";
		};
		SecondImagePositionYSlider.PreviewMouseDown += delegate
		{
			_lastClickedSlider = "SecondY";
		};
		SecondImageScaleSlider.PreviewMouseDown += delegate
		{
			_lastClickedSlider = "SecondScale";
		};
		ThirdImagePositionXSlider.PreviewMouseDown += delegate
		{
			_lastClickedSlider = "ThirdX";
		};
		ThirdImagePositionYSlider.PreviewMouseDown += delegate
		{
			_lastClickedSlider = "ThirdY";
		};
		ThirdImageScaleSlider.PreviewMouseDown += delegate
		{
			_lastClickedSlider = "ThirdScale";
		};
	}

	private void SetupTextBoxKeyboardHandlers()
	{
		PositionXTextBox.GotFocus += delegate
		{
			_lastClickedArrowButton = "X";
		};
		PositionYTextBox.GotFocus += delegate
		{
			_lastClickedArrowButton = "Y";
		};
		ScaleTextBox.GotFocus += delegate
		{
			_lastClickedArrowButton = "Scale";
		};
		SecondImagePositionXTextBox.GotFocus += delegate
		{
			_lastClickedArrowButton = "SecondX";
		};
		SecondImagePositionYTextBox.GotFocus += delegate
		{
			_lastClickedArrowButton = "SecondY";
		};
		SecondImageScaleTextBox.GotFocus += delegate
		{
			_lastClickedArrowButton = "SecondScale";
		};
		ThirdImagePositionXTextBox.GotFocus += delegate
		{
			_lastClickedArrowButton = "ThirdX";
		};
		ThirdImagePositionYTextBox.GotFocus += delegate
		{
			_lastClickedArrowButton = "ThirdY";
		};
		ThirdImageScaleTextBox.GotFocus += delegate
		{
			_lastClickedArrowButton = "ThirdScale";
		};
	}

	private void HandleSliderMouseWheel(object sender, MouseWheelEventArgs e, string sliderType)
	{
		if (_lastClickedSlider != sliderType)
		{
			return;
		}
		e.Handled = true;
		bool flag = e.Delta > 0;
		switch (sliderType)
		{
		case "X":
			if (flag)
			{
				PositionXUp_Click(sender, e);
			}
			else
			{
				PositionXDown_Click(sender, e);
			}
			break;
		case "Y":
			if (flag)
			{
				PositionYUp_Click(sender, e);
			}
			else
			{
				PositionYDown_Click(sender, e);
			}
			break;
		case "Scale":
			if (flag)
			{
				ScaleUp_Click(sender, e);
			}
			else
			{
				ScaleDown_Click(sender, e);
			}
			break;
		case "SecondX":
			if (flag)
			{
				SecondImagePositionXUp_Click(sender, e);
			}
			else
			{
				SecondImagePositionXDown_Click(sender, e);
			}
			break;
		case "SecondY":
			if (flag)
			{
				SecondImagePositionYUp_Click(sender, e);
			}
			else
			{
				SecondImagePositionYDown_Click(sender, e);
			}
			break;
		case "SecondScale":
			if (flag)
			{
				SecondImageScaleUp_Click(sender, e);
			}
			else
			{
				SecondImageScaleDown_Click(sender, e);
			}
			break;
		case "ThirdX":
			if (flag)
			{
				ThirdImagePositionXUp_Click(sender, e);
			}
			else
			{
				ThirdImagePositionXDown_Click(sender, e);
			}
			break;
		case "ThirdY":
			if (flag)
			{
				ThirdImagePositionYUp_Click(sender, e);
			}
			else
			{
				ThirdImagePositionYDown_Click(sender, e);
			}
			break;
		case "ThirdScale":
			if (flag)
			{
				ThirdImageScaleUp_Click(sender, e);
			}
			else
			{
				ThirdImageScaleDown_Click(sender, e);
			}
			break;
		}
	}

}
