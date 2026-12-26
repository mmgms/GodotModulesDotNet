using Godot;
using System;
namespace Synth;

public class Compressor
{
	public double thresholdDB;
	public double smoothWidthDb;
	public double ratio;
	public double targetReductionDb;
	public double smoothedReductionDb;
	private double decaySpeed = 1;
	private double attackSpeed = 1;

	public Compressor(double thresholdDB = -10, double smoothWidthDb = 10, double ratio = 3)
	{
		this.thresholdDB = thresholdDB;
		this.smoothWidthDb = smoothWidthDb;
		this.ratio = ratio;
	}
	public double applyVolumeCurve(double inputDb, double thresholdDB, double smoothWidthDb, double ratio)
	{
		double curveStartDb = thresholdDB - smoothWidthDb/2;
		double excess = inputDb - curveStartDb;

		if (excess <= 0) return inputDb;

		if (excess > smoothWidthDb) return thresholdDB + (inputDb - thresholdDB) / ratio;

		double outputAtEndOfWindow = thresholdDB + smoothWidthDb / (2 * ratio);
		double smoothT = excess /smoothWidthDb;
		
		return quadraticBezier1d(curveStartDb, thresholdDB, outputAtEndOfWindow, smoothT);
	}

	static double quadraticBezier1d(double a, double b, double c, double t)
	{
		return t * t * (a - 2 * b + c) + t * 2 * (b - a) + a;
	}

	public void update(double[] buffer, double timestep)
	{
		for (int i=0; i<buffer.Length; i++)
		{
			buffer[i] = updateSingle(buffer[i], timestep);
		}
	}

	public double updateSingle(double val, double timestep)
	{
		if(val == 0)
		{
			return val;
		}

		double inputDb = SoundUtils.signedAmplitudeToDb(val);
		double reductionDb = inputDb - applyVolumeCurve(inputDb, thresholdDB, smoothWidthDb, ratio);
		targetReductionDb = Mathf.Max(targetReductionDb, Mathf.Max(0, reductionDb));

		targetReductionDb -= targetReductionDb * timestep * decaySpeed;
		smoothedReductionDb += (targetReductionDb - smoothedReductionDb) * timestep * attackSpeed;

		double outputDb = inputDb - smoothedReductionDb;
		var outp = SoundUtils.dbToAmplitude(outputDb) * Mathf.Sign(val);
		return outp;

	}

}
