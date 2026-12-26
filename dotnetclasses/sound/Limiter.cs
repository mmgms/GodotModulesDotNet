using Godot;
namespace Synth;
public static class Limiter
{
	
	public static void limitAudioBuffer(double[] buffer, double maxAmplitude = 1)
	{
		for (int i = 0; i < buffer.Length; i++)
		{

			var val = buffer[i];

			buffer[i] = limit(val, maxAmplitude);
		}
	}

	public static double limit(double val, double maxAmplitude=1)
	{
		if (Mathf.Abs(val) > maxAmplitude)
		{
			return maxAmplitude * Mathf.Sign(val);
		}

		return val;
	}
}