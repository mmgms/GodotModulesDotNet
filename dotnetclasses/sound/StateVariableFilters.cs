using System;

namespace Synth.SVF;

public class Filter
{
	public enum Mode {LowPass, HighPass, BandPass}
	public Mode mode;
	private double z1;
	private double z2;
	private double c1;
	private double c2;
	private double d0;
	private double d1;
	private double d2;
	private double sampleRate;
	public static (double, double) getCCoeff(double sampleRate, double resonanceFrequency, double qualityFactor)
	{
		var F = resonanceFrequency / sampleRate;
		var Q = qualityFactor;

		var w = 2 * Math.Tan(Math.PI * F);
		var a = w / Q;
		var b = Math.Pow(w, 2);

		var c1 = (a + b) / (1 + a / 2 + b / 4);
		var c2 = b / (a + b);

		return (c1, c2);
	}

	public Filter(Mode mode, double sampleRate, double resonanceFrequency, double qualityFactor=0.71)
	{
		this.mode = mode;
		this.sampleRate = sampleRate;
		updateCoefficients(resonanceFrequency, qualityFactor);
	}

	public void updateCoefficients(double resonanceFrequency, double qualityFactor=0.71)
	{
		(c1, c2) = getCCoeff(sampleRate, resonanceFrequency, qualityFactor);

		switch(mode)
		{
			case Mode.LowPass:
		d0 = c1 * c2 / 4;
		d1 = c2;
		d2 = 1;
			break;
			case Mode.HighPass:
		d0 = 1 - c1/2 + c1 * c2 /4;
		d1 = 0;
		d2 = 0;
			break;
			case Mode.BandPass:
		d0 = (1-c2)*c1/2;
		d1 = 1 - c2;
		d2 = 0;
			break;
		}
	}

	public double process(double sample)
	{
		var x = sample - z1 - z2;	
		var outp = d0 * x + d1 * z1 + d2 * z2;
		z2 += c2 * z1;
		z1 += c1 * x;

		return outp;
	}

}