using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Media;
using System.Windows.Forms;

namespace MeshCo3D;

internal sealed class SplashForm : Form
{

	private const string CreditLead = "desenvolvido por ";

	private const string CreditName = "MeshCo3D • Corporation";

	private readonly Timer _life;

	private readonly Font _title;

	private readonly Font _sub;

	private readonly Font _credit;

	private readonly Font _hint;

	private Image _logo;

	private MemoryStream _audio;

	private SoundPlayer _player;

	public static void ShowSplash()
	{
		try
		{
			using SplashForm splashForm = new SplashForm();
			splashForm.ShowDialog();
		}
		catch (Exception ex)
		{
			Log.W("splash: falhou (" + ex.Message + ")");
		}
	}

	public SplashForm()
	{
		Text = "MeshCo3D";
		FormBorderStyle = FormBorderStyle.None;
		StartPosition = FormStartPosition.CenterScreen;
		ClientSize = new Size(470, 300);
		BackColor = Color.FromArgb(6, 19, 29);
		DoubleBuffered = true;
		ShowInTaskbar = false;
		TopMost = true;
		KeyPreview = true;
		_title = new Font("Segoe UI Semibold", 23f, FontStyle.Bold, GraphicsUnit.Pixel);
		_sub = new Font("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel);
		_credit = new Font("Segoe UI", 12.5f, FontStyle.Regular, GraphicsUnit.Pixel);
		_hint = new Font("Segoe UI", 11f, FontStyle.Regular, GraphicsUnit.Pixel);
		try
		{
			_logo = Image.FromFile(Paths.In("assets/icon256.png"));
		}
		catch (Exception)
		{
			_logo = null;
		}
		_life = new Timer();
		_life.Interval = 3200;
		_life.Tick += (object param0, EventArgs param1) =>
		{
			Close();
		};
	}

	protected override void OnLoad(EventArgs e)
	{
		base.OnLoad(e);
		try
		{
			using GraphicsPath path = RoundedRect(new Rectangle(0, 0, Width, Height), 18);
			Region region = Region;
			Region = new Region(path);
			region?.Dispose();
		}
		catch (Exception)
		{
		}
	}

	protected override void OnShown(EventArgs e)
	{
		base.OnShown(e);
		PlaySound();
		_life.Start();
		Log.W("splash: aberto · som " + FutureTone().Length / 2 + " amostras");
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		Rectangle clientRectangle = ClientRectangle;
		using (LinearGradientBrush brush = new LinearGradientBrush(clientRectangle, Color.FromArgb(13, 45, 60), Color.FromArgb(5, 17, 27), 90f))
		{
			graphics.FillRectangle(brush, clientRectangle);
		}
		using (GraphicsPath graphicsPath = new GraphicsPath())
		{
			graphicsPath.AddEllipse(clientRectangle.Width / 2 - 190, -170, 380, 300);
			using PathGradientBrush pathGradientBrush = new PathGradientBrush(graphicsPath);
			pathGradientBrush.CenterColor = Color.FromArgb(64, 50, 210, 225);
			pathGradientBrush.SurroundColors = new Color[1] { Color.FromArgb(0, 50, 210, 225) };
			graphics.FillPath(pathGradientBrush, graphicsPath);
		}
		using (Pen pen = new Pen(Color.FromArgb(70, 110, 226, 235)))
		{
			graphics.DrawRectangle(pen, 0, 0, clientRectangle.Width - 1, clientRectangle.Height - 1);
		}
		if (_logo != null)
		{
			int num = 92;
			graphics.DrawImage(_logo, new Rectangle((clientRectangle.Width - num) / 2, 34, num, num));
		}
		using (StringFormat stringFormat = new StringFormat())
		{
			stringFormat.Alignment = StringAlignment.Center;
			stringFormat.LineAlignment = StringAlignment.Near;
			using (SolidBrush brush2 = new SolidBrush(Color.FromArgb(229, 253, 255)))
			{
				graphics.DrawString("MeshCo3D", _title, brush2, new RectangleF(0f, 140f, clientRectangle.Width, 34f), stringFormat);
			}
			using SolidBrush brush3 = new SolidBrush(Color.FromArgb(139, 188, 198));
			graphics.DrawString("capturar · deduzir esqueleto · baixar", _sub, brush3, new RectangleF(0f, 174f, clientRectangle.Width, 20f), stringFormat);
		}
		DrawCredit(graphics, clientRectangle);
		using SolidBrush brush4 = new SolidBrush(Color.FromArgb(102, 157, 170));
		using StringFormat stringFormat2 = new StringFormat();
		stringFormat2.Alignment = StringAlignment.Center;
		graphics.DrawString("clique para continuar", _hint, brush4, new RectangleF(0f, 264f, clientRectangle.Width, 18f), stringFormat2);
	}

	private void DrawCredit(Graphics g, Rectangle r)
	{
		SizeF leadSize = g.MeasureString(CreditLead, _credit);
		SizeF nameSize = g.MeasureString(CreditName, _credit);
		float x = ((float)r.Width - (leadSize.Width + nameSize.Width)) / 2f;
		const float y = 214f;
		using (SolidBrush leadBrush = new SolidBrush(Color.FromArgb(142, 184, 195)))
		{
			g.DrawString(CreditLead, _credit, leadBrush, x, y);
		}
		using (SolidBrush nameBrush = new SolidBrush(Color.FromArgb(100, 231, 236)))
		{
			g.DrawString(CreditName, _credit, nameBrush, x + leadSize.Width, y);
		}
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button == MouseButtons.Left)
		{
			Close();
		}
	}
	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		Close();
	}

	protected override void OnFormClosed(FormClosedEventArgs e)
	{
		_life.Stop();
		_life.Dispose();
		if (_player != null)
		{
			_player.Dispose();
			_player = null;
		}
		if (_audio != null)
		{
			_audio.Dispose();
			_audio = null;
		}
		if (_logo != null)
		{
			_logo.Dispose();
			_logo = null;
		}
		_title.Dispose();
		_sub.Dispose();
		_credit.Dispose();
		_hint.Dispose();
		base.OnFormClosed(e);
	}

	private void PlaySound()
	{
		try
		{
			_audio = new MemoryStream(FutureTone());
			_player = new SoundPlayer(_audio);
			_player.Play();
		}
		catch (Exception ex)
		{
			Log.W("splash: som indisponível (" + ex.Message + ")");
		}
	}

	public static byte[] FutureTone()
	{
		int num = 74970;
		short[] array = new short[num];
		double[] array2 = new double[4] { 523.25, 659.25, 783.99, 1046.5 };
		for (int i = 0; i < num; i++)
		{
			double num2 = (double)i / 44100.0;
			double num3 = 0.0;
			for (int j = 0; j < array2.Length; j++)
			{
				double num4 = num2 - 0.13 * (double)j;
				if (!(num4 <= 0.0))
				{
					double num5 = Math.Min(1.0, num4 / 0.012) * Math.Exp((0.0 - num4) * 2.1);
					double num6 = array2[j];
					num3 += num5 * (Math.Sin(Math.PI * 2.0 * num6 * num4) + 0.22 * Math.Sin(Math.PI * 2.0 * num6 * 3.0 * num4));
				}
			}
			double num7 = 0.05 * Math.Sin(Math.PI * 4186.0 * num2) * Math.Exp((0.0 - num2) * 2.6);
			num7 *= 0.65 + 0.35 * Math.Sin(Math.PI * 12.0 * num2);
			num3 = (num3 + num7) * Math.Min(1.0, num2 / 0.02) * Math.Min(1.0, (1.7 - num2) / 0.4);
			if (num3 > 1.0)
			{
				num3 = 1.0;
			}
			else if (num3 < -1.0)
			{
				num3 = -1.0;
			}
			array[i] = (short)(num3 * 0.3 * 32767.0);
		}
		return Wav(array, 44100);
	}

	private static byte[] Wav(short[] pcm, int rate)
	{
		int num = pcm.Length * 2;
		using MemoryStream memoryStream = new MemoryStream(44 + num);
		using BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
		binaryWriter.Write(new char[4] { 'R', 'I', 'F', 'F' });
		binaryWriter.Write(36 + num);
		binaryWriter.Write(new char[4] { 'W', 'A', 'V', 'E' });
		binaryWriter.Write(new char[4] { 'f', 'm', 't', ' ' });
		binaryWriter.Write(16);
		binaryWriter.Write((short)1);
		binaryWriter.Write((short)1);
		binaryWriter.Write(rate);
		binaryWriter.Write(rate * 2);
		binaryWriter.Write((short)2);
		binaryWriter.Write((short)16);
		binaryWriter.Write(new char[4] { 'd', 'a', 't', 'a' });
		binaryWriter.Write(num);
		for (int i = 0; i < pcm.Length; i++)
		{
			binaryWriter.Write(pcm[i]);
		}
		binaryWriter.Flush();
		return memoryStream.ToArray();
	}

	private static GraphicsPath RoundedRect(Rectangle r, int radius)
	{
		int num = radius * 2;
		GraphicsPath graphicsPath = new GraphicsPath();
		graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}
}
