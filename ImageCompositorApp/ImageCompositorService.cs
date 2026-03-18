using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace ImageCompositorApp;

public class ImageCompositorService : IDisposable
{
	private readonly string _layoutPath;

	private readonly string _outputFolder;

	private Bitmap? _layout;

	private Bitmap? _mask;

	private FrameType _frameType = FrameType.AutoDetect;

	private bool _preserveFrameTransparency = true;

	private bool _featherEdges = true;

	private int _featherAmount = 2;

	public ImageCompositorService(string layoutPath, string outputFolder)
	{
		_layoutPath = layoutPath;
		_outputFolder = outputFolder;
		LoadLayout();
	}

	public void SetFrameType(FrameType frameType)
	{
		_frameType = frameType;
	}

	public void SetMask(Bitmap mask)
	{
		_mask = mask;
		_frameType = FrameType.CustomMask;
	}

	public void SetProcessingOptions(bool preserveTransparency, bool featherEdges, int featherAmount)
	{
		_preserveFrameTransparency = preserveTransparency;
		_featherEdges = featherEdges;
		_featherAmount = featherAmount;
	}

	private void LoadLayout()
	{
		try
		{
			if (!string.IsNullOrEmpty(_layoutPath) && File.Exists(_layoutPath))
			{
				_layout = new Bitmap(_layoutPath);
				if (_frameType == FrameType.AutoDetect)
				{
					_frameType = DetectFrameType(_layout);
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception("Error loading layout image: " + ex.Message, ex);
		}
	}

	private FrameType DetectFrameType(Bitmap image)
	{
		try
		{
			if (image.PixelFormat == PixelFormat.Format32bppArgb || image.PixelFormat == PixelFormat.Format32bppPArgb)
			{
				for (int i = 0; i < image.Height; i++)
				{
					for (int j = 0; j < image.Width; j++)
					{
						if (image.GetPixel(j, i).A < byte.MaxValue)
						{
							return FrameType.Complex;
						}
					}
				}
			}
			if (IsCircularPattern(image))
			{
				return FrameType.Circular;
			}
			if (IsRectangularPattern(image))
			{
				return FrameType.Rectangular;
			}
			return FrameType.Complex;
		}
		catch
		{
			return FrameType.Rectangular;
		}
	}

	private bool IsCircularPattern(Bitmap image)
	{
		int x = image.Width / 2;
		int y = image.Height / 2;
		int num = Math.Min(image.Width, image.Height) / 3;
		Color pixel = image.GetPixel(x, y);
		Color pixel2 = image.GetPixel(0, 0);
		double num2 = Math.Abs(pixel.R - pixel2.R) + Math.Abs(pixel.G - pixel2.G) + Math.Abs(pixel.B - pixel2.B);
		return num2 > 50.0;
	}

	private bool IsRectangularPattern(Bitmap image)
	{
		Color pixel = image.GetPixel(0, 0);
		Color pixel2 = image.GetPixel(image.Width - 1, 0);
		Color pixel3 = image.GetPixel(0, image.Height - 1);
		Color pixel4 = image.GetPixel(image.Width - 1, image.Height - 1);
		double num = Math.Abs(pixel.R - pixel2.R) + Math.Abs(pixel.G - pixel2.G) + Math.Abs(pixel.B - pixel2.B) + Math.Abs(pixel3.R - pixel4.R) + Math.Abs(pixel3.G - pixel4.G) + Math.Abs(pixel3.B - pixel4.B);
		return num < 30.0;
	}

	private Bitmap GenerateMask(Bitmap frame)
	{
		int width = frame.Width;
		int height = frame.Height;
		Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
		using (Graphics graphics = Graphics.FromImage(bitmap))
		{
			graphics.Clear(Color.Transparent);
		}
		switch (_frameType)
		{
		case FrameType.Rectangular:
			GenerateRectangularMask(bitmap, width, height);
			break;
		case FrameType.Circular:
			GenerateCircularMask(bitmap, width, height);
			break;
		case FrameType.Oval:
			GenerateOvalMask(bitmap, width, height);
			break;
		case FrameType.Complex:
			GenerateComplexMask(bitmap, frame);
			break;
		case FrameType.CustomMask:
			if (_mask != null && _mask.Width == width && _mask.Height == height)
			{
				return _mask;
			}
			break;
		}
		if (_featherEdges && _featherAmount > 0)
		{
			bitmap = ApplyFeathering(bitmap, _featherAmount);
		}
		return bitmap;
	}

	private void GenerateRectangularMask(Bitmap mask, int width, int height)
	{
		int num = Math.Min(width, height) / 10;
		Rectangle rect = new Rectangle(num, num, width - 2 * num, height - 2 * num);
		using Graphics graphics = Graphics.FromImage(mask);
		using SolidBrush brush = new SolidBrush(Color.White);
		graphics.FillRectangle(brush, rect);
	}

	private void GenerateCircularMask(Bitmap mask, int width, int height)
	{
		int num = width / 2;
		int num2 = height / 2;
		int num3 = Math.Min(width, height) * 40 / 100;
		using Graphics graphics = Graphics.FromImage(mask);
		using SolidBrush brush = new SolidBrush(Color.White);
		graphics.FillEllipse(brush, num - num3, num2 - num3, num3 * 2, num3 * 2);
	}

	private void GenerateOvalMask(Bitmap mask, int width, int height)
	{
		int num = width / 6;
		int num2 = height / 6;
		Rectangle rect = new Rectangle(num, num2, width - 2 * num, height - 2 * num2);
		using Graphics graphics = Graphics.FromImage(mask);
		using SolidBrush brush = new SolidBrush(Color.White);
		graphics.FillEllipse(brush, rect);
	}

	private void GenerateComplexMask(Bitmap mask, Bitmap frame)
	{
		int x = frame.Width / 2;
		int y = frame.Height / 2;
		Color pixel = frame.GetPixel(x, y);
		bool[,] array = new bool[frame.Width, frame.Height];
		Queue<Point> queue = new Queue<Point>();
		queue.Enqueue(new Point(x, y));
		while (queue.Count > 0)
		{
			Point point = queue.Dequeue();
			int x2 = point.X;
			int y2 = point.Y;
			if (x2 >= 0 && x2 < frame.Width && y2 >= 0 && y2 < frame.Height && !array[x2, y2])
			{
				array[x2, y2] = true;
				Color pixel2 = frame.GetPixel(x2, y2);
				double num = Math.Abs(pixel2.R - pixel.R) + Math.Abs(pixel2.G - pixel.G) + Math.Abs(pixel2.B - pixel.B);
				if (num < 30.0)
				{
					mask.SetPixel(x2, y2, Color.White);
					queue.Enqueue(new Point(x2 + 1, y2));
					queue.Enqueue(new Point(x2 - 1, y2));
					queue.Enqueue(new Point(x2, y2 + 1));
					queue.Enqueue(new Point(x2, y2 - 1));
				}
			}
		}
	}

	private Bitmap ApplyFeathering(Bitmap mask, int featherAmount)
	{
		Bitmap bitmap = new Bitmap(mask);
		for (int i = 0; i < mask.Height; i++)
		{
			for (int j = 0; j < mask.Width; j++)
			{
				Color pixel = mask.GetPixel(j, i);
				if (pixel.A > 0)
				{
					int num = FindNearestTransparent(mask, j, i, featherAmount);
					if (num < featherAmount)
					{
						int alpha = 255 * num / featherAmount;
						bitmap.SetPixel(j, i, Color.FromArgb(alpha, pixel.R, pixel.G, pixel.B));
					}
				}
			}
		}
		return bitmap;
	}

	private int FindNearestTransparent(Bitmap mask, int x, int y, int maxDistance)
	{
		for (int i = 1; i <= maxDistance; i++)
		{
			for (int j = -i; j <= i; j++)
			{
				for (int k = -i; k <= i; k++)
				{
					int num = x + j;
					int num2 = y + k;
					if (num >= 0 && num < mask.Width && num2 >= 0 && num2 < mask.Height && mask.GetPixel(num, num2).A == 0)
					{
						return i;
					}
				}
			}
		}
		return maxDistance;
	}

	public string CompositeImage(string inputImagePath, int positionX = 0, int positionY = 0, float scalePercent = 100f, int fixedWidth = 0, int fixedHeight = 0, bool applyGrayscale = false, int? paperWidth = null, int? paperHeight = null)
	{
		try
		{
			if (_layout == null)
			{
				LoadLayout();
			}
			if (_layout == null)
			{
				throw new Exception("Layout image is not loaded");
			}
			using Bitmap bitmap = new Bitmap(inputImagePath);
			Bitmap bitmap2 = bitmap;
			Bitmap bitmap3 = null;
			if (applyGrayscale)
			{
				bitmap3 = ApplyGrayscale(bitmap);
				bitmap2 = bitmap3;
			}
			try
			{
				int num;
				int num2;
				if (paperWidth.HasValue && paperHeight.HasValue && paperWidth.Value > 0 && paperHeight.Value > 0)
				{
					num = paperWidth.Value;
					num2 = paperHeight.Value;
				}
				else
				{
					num = _layout.Width;
					num2 = _layout.Height;
				}
				using Bitmap bitmap4 = new Bitmap(num, num2, PixelFormat.Format32bppArgb);
				using Graphics graphics = Graphics.FromImage(bitmap4);
				bitmap4.SetResolution(300f, 300f);
				graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
				graphics.SmoothingMode = SmoothingMode.HighQuality;
				graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
				graphics.CompositingQuality = CompositingQuality.HighQuality;
				graphics.Clear(Color.White);
				float num3 = 1f;
				float num4 = 1f;
				float num5 = 1f;
				if (paperWidth.HasValue && paperHeight.HasValue && paperWidth.Value > 0 && paperHeight.Value > 0)
				{
					num3 = (float)num / (float)_layout.Width;
					num4 = (float)num2 / (float)_layout.Height;
					num5 = (num3 + num4) / 2f;
				}
				if (paperWidth.HasValue && paperHeight.HasValue && paperWidth.Value > 0 && paperHeight.Value > 0)
				{
					int width = (int)((float)_layout.Width * num3);
					int height = (int)((float)_layout.Height * num4);
					graphics.DrawImage(_layout, 0, 0, width, height);
				}
				else
				{
					graphics.DrawImage(_layout, 0, 0);
				}
				int num6;
				int num7;
				if (fixedWidth > 0 && fixedHeight > 0)
				{
					num6 = (int)((float)fixedWidth * num5);
					num7 = (int)((float)fixedHeight * num5);
				}
				else
				{
					float num8 = scalePercent / 100f;
					num6 = (int)((float)bitmap2.Width * num8 * num5);
					num7 = (int)((float)bitmap2.Height * num8 * num5);
				}
				int num9 = num / 2;
				int num10 = num2 / 2;
				int num11 = (int)((float)positionX * num3);
				int num12 = (int)((float)positionY * num4);
				int x = num9 - num6 / 2 + num11;
				int y = num10 - num7 / 2 + num12;
				graphics.DrawImage(bitmap2, new Rectangle(x, y, num6, num7), new Rectangle(0, 0, bitmap2.Width, bitmap2.Height), GraphicsUnit.Pixel);
				string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(inputImagePath);
				string path = fileNameWithoutExtension + "_composited.png";
				string text = Path.Combine(_outputFolder, path);
				int num13 = 1;
				while (File.Exists(text))
				{
					path = $"{fileNameWithoutExtension}_composited_{num13}.png";
					text = Path.Combine(_outputFolder, path);
					num13++;
				}
				bitmap4.Save(text, ImageFormat.Png);
				return text;
			}
			finally
			{
				bitmap3?.Dispose();
			}
		}
		catch (Exception ex)
		{
			throw new Exception("Error compositing image: " + ex.Message, ex);
		}
	}

	private void DrawImageThroughMask(Graphics graphics, Bitmap inputImage, Bitmap mask, Rectangle destRect)
	{
		using Bitmap bitmap = new Bitmap(mask.Width, mask.Height, PixelFormat.Format32bppArgb);
		using Graphics graphics2 = Graphics.FromImage(bitmap);
		graphics2.InterpolationMode = InterpolationMode.HighQualityBicubic;
		graphics2.SmoothingMode = SmoothingMode.HighQuality;
		graphics2.DrawImage(inputImage, new Rectangle(0, 0, mask.Width, mask.Height), new Rectangle(0, 0, inputImage.Width, inputImage.Height), GraphicsUnit.Pixel);
		for (int i = 0; i < mask.Height; i++)
		{
			for (int j = 0; j < mask.Width; j++)
			{
				Color pixel = mask.GetPixel(j, i);
				if (pixel.A > 0)
				{
					Color pixel2 = bitmap.GetPixel(j, i);
					int a = pixel.A;
					bitmap.SetPixel(j, i, Color.FromArgb(a, pixel2.R, pixel2.G, pixel2.B));
				}
				else
				{
					bitmap.SetPixel(j, i, Color.Transparent);
				}
			}
		}
		graphics.DrawImage(bitmap, destRect);
	}

	private Bitmap ApplyGrayscale(Bitmap original)
	{
		Bitmap bitmap = new Bitmap(original.Width, original.Height, PixelFormat.Format32bppArgb);
		for (int i = 0; i < original.Height; i++)
		{
			for (int j = 0; j < original.Width; j++)
			{
				Color pixel = original.GetPixel(j, i);
				int num = (int)((double)(int)pixel.R * 0.299 + (double)(int)pixel.G * 0.587 + (double)(int)pixel.B * 0.114);
				bitmap.SetPixel(j, i, Color.FromArgb(pixel.A, num, num, num));
			}
		}
		return bitmap;
	}

	public string CompositeMultipleImages(List<(string imagePath, int positionX, int positionY, float scale, int fixedWidth, int fixedHeight, bool applyGrayscale)> images, int? paperWidth = null, int? paperHeight = null)
	{
		try
		{
			if (_layout == null)
			{
				LoadLayout();
			}
			if (_layout == null)
			{
				throw new Exception("Layout image is not loaded");
			}
			if (images == null || images.Count == 0)
			{
				throw new Exception("No images provided for compositing");
			}
			int num;
			int num2;
			if (paperWidth.HasValue && paperHeight.HasValue && paperWidth.Value > 0 && paperHeight.Value > 0)
			{
				num = paperWidth.Value;
				num2 = paperHeight.Value;
			}
			else
			{
				num = _layout.Width;
				num2 = _layout.Height;
			}
			using Bitmap bitmap = new Bitmap(num, num2, PixelFormat.Format32bppArgb);
			using Graphics graphics = Graphics.FromImage(bitmap);
			bitmap.SetResolution(300f, 300f);
			graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
			graphics.SmoothingMode = SmoothingMode.HighQuality;
			graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
			graphics.CompositingQuality = CompositingQuality.HighQuality;
			graphics.Clear(Color.White);
			float num3 = 1f;
			float num4 = 1f;
			float num5 = 1f;
			if (paperWidth.HasValue && paperHeight.HasValue && paperWidth.Value > 0 && paperHeight.Value > 0)
			{
				num3 = (float)num / (float)_layout.Width;
				num4 = (float)num2 / (float)_layout.Height;
				num5 = (num3 + num4) / 2f;
			}
			if (paperWidth.HasValue && paperHeight.HasValue && paperWidth.Value > 0 && paperHeight.Value > 0)
			{
				int width = (int)((float)_layout.Width * num3);
				int height = (int)((float)_layout.Height * num4);
				graphics.DrawImage(_layout, 0, 0, width, height);
			}
			else
			{
				graphics.DrawImage(_layout, 0, 0);
			}
			List<Bitmap> list = new List<Bitmap>();
			try
			{
				foreach (var image in images)
				{
					if (string.IsNullOrEmpty(image.imagePath) || !File.Exists(image.imagePath))
					{
						continue;
					}
					using Bitmap bitmap2 = new Bitmap(image.imagePath);
					Bitmap bitmap3 = bitmap2;
					Bitmap bitmap4 = null;
					if (image.applyGrayscale)
					{
						bitmap4 = ApplyGrayscale(bitmap2);
						bitmap3 = bitmap4;
						list.Add(bitmap4);
					}
					int num6;
					int num7;
					if (image.fixedWidth > 0 && image.fixedHeight > 0)
					{
						num6 = (int)((float)image.fixedWidth * num5);
						num7 = (int)((float)image.fixedHeight * num5);
					}
					else
					{
						float num8 = image.scale / 100f;
						num6 = (int)((float)bitmap3.Width * num8 * num5);
						num7 = (int)((float)bitmap3.Height * num8 * num5);
					}
					int num9 = num / 2;
					int num10 = num2 / 2;
					int num11 = (int)((float)image.positionX * num3);
					int num12 = (int)((float)image.positionY * num4);
					int x = num9 - num6 / 2 + num11;
					int y = num10 - num7 / 2 + num12;
					graphics.DrawImage(bitmap3, new Rectangle(x, y, num6, num7), new Rectangle(0, 0, bitmap3.Width, bitmap3.Height), GraphicsUnit.Pixel);
				}
			}
			finally
			{
				foreach (Bitmap item in list)
				{
					item?.Dispose();
				}
			}
			string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(images[0].imagePath);
			string path = fileNameWithoutExtension + "_multi_composited.png";
			string text = Path.Combine(_outputFolder, path);
			int num13 = 1;
			while (File.Exists(text))
			{
				path = $"{fileNameWithoutExtension}_multi_composited_{num13}.png";
				text = Path.Combine(_outputFolder, path);
				num13++;
			}
			bitmap.Save(text, ImageFormat.Png);
			return text;
		}
		catch (Exception ex)
		{
			throw new Exception("Error compositing multiple images: " + ex.Message, ex);
		}
	}

	public void Dispose()
	{
		_layout?.Dispose();
		_mask?.Dispose();
	}
}
