namespace ImageCompositorApp;

public class ProfileData
{
	public string TemplateFilePath { get; set; } = "";

	public string InputFolder { get; set; } = "";

	public string OutputFolder { get; set; } = "";

	public int Width { get; set; } = 0;

	public int Height { get; set; } = 0;

	public bool IsGrayscaleEnabled { get; set; } = false;

	public int PositionX { get; set; } = 0;

	public int PositionY { get; set; } = 0;

	public float Scale { get; set; } = 100f;

	public int ImageCountMode { get; set; } = 1;

	public string SelectedLayout { get; set; } = "";

	public double PreviewZoomPercent { get; set; } = 100.0;

	public int SecondImageWidth { get; set; } = 0;

	public int SecondImageHeight { get; set; } = 0;

	public bool IsSecondImageGrayscaleEnabled { get; set; } = false;

	public int SecondImagePositionX { get; set; } = 0;

	public int SecondImagePositionY { get; set; } = 0;

	public float SecondImageScale { get; set; } = 100f;

	public int ThirdImageWidth { get; set; } = 0;

	public int ThirdImageHeight { get; set; } = 0;

	public bool IsThirdImageGrayscaleEnabled { get; set; } = false;

	public int ThirdImagePositionX { get; set; } = 0;

	public int ThirdImagePositionY { get; set; } = 0;

	public float ThirdImageScale { get; set; } = 100f;

	public string PreviewBackgroundColor { get; set; } = "#FFFFFFFF";

	public bool UseInternalPrintFormat { get; set; } = true;
}
