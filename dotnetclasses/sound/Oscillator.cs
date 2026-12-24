using System;
using System.Linq;
using Godot;
using static Godot.Mathf;

namespace Synth;
public static class Oscillators
{
	
	public enum Type {Sine, Square, Triangle, SawAnalog, SawDig, Noise, GaussianNoise}

	//between 0 and 1
	public static double getValue(Type type, double hz, double time, double lfoHz = 0, double lfoAmpl = 0, int sawFreq=50)
	{
		double freq = Tau * hz * time + lfoAmpl * hz * (Sin(Tau * lfoHz * time));
		switch(type)
		{
			case Type.Sine:
			return Sin(freq);
			case Type.Square:
			return Sin(freq) > 0 ? 1f : -1f;
			case Type.Triangle:
			return Asin(Sin(freq)) * (2f / Pi);
			case Type.SawAnalog:
				{
					double val = 0;
					foreach (var i in Enumerable.Range(1, sawFreq))
					{
						val += Sin(i*freq)/i;
					}
					return val  * 2f /Pi;
				}
			case Type.SawDig:
			return (2f / Pi) * hz * Pi * PosMod(time, 1/hz) - Pi/2f;
			case Type.Noise:
			return 2f * Random.Shared.NextSingle() - 1f;
			case Type.GaussianNoise:
			var r1 = Random.Shared.NextDouble();
			var r2 = Random.Shared.NextDouble();
			return (double) Mathf.Sqrt( -2.0 * Mathf.Log( r1 )) * Mathf.Cos( 2.0 * Mathf.Pi * r2 );

		}
		return 0;
	}


	public static double getValueSquare(double hz, double time, double pw= 0.5, double phaseOff=0)
	{
		pw = Mathf.Clamp(pw, 0.01, 0.99);
		phaseOff = Mathf.Clamp(phaseOff, 0, 2 * Pi);
		double period = 1/hz;
		time = time + phaseOff / (2 * Pi) * period;
		double percWithinPeriod = Mathf.PosMod(time, period)/period;
		return percWithinPeriod < pw ? 0.5 : -0.5;

	}


}