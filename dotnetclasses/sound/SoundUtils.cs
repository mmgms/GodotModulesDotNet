using System;

namespace Synth;
public static class SoundUtils
{
	
	public static double signedAmplitudeToDb(double amp) => 10 * Math.Log10(amp * amp); 
	public static double dbToAmplitude(double db) => Math.Pow(10, db / 20); 
}