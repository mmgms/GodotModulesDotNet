using System;

namespace Synth.SVF;
public class LowPassFilter
{

	private double z1;
	private double z2;

	private double c1;
	private double c2;
	private double d0;
	private double sampleRate;

	public LowPassFilter(double sampleRate, double resonanceFrequency, double qualityFactor=0.71)
	{
		this.sampleRate = sampleRate;
		updateCoefficients(resonanceFrequency, qualityFactor);
	}

	public void updateCoefficients(double resonanceFrequency, double qualityFactor=0.71)
	{
		var F = resonanceFrequency / sampleRate;
		var Q = qualityFactor;

		var w = 2 * Math.Tan(Math.PI * F);
		var a = w / Q;
		var b = Math.Pow(w, 2);

		c1 = (a + b) / (1 + a / 2 + b / 4);
		c2 = b / (a + b);

		d0 = c1 * c2 / 4;
	}

	public double process(double sample)
	{
		var x = sample - z1 - z2;	
		z2 += c2 * z1;

		var outp = d0 * x + z2;
		z1 += c1 * x;

		return outp;

	}

}