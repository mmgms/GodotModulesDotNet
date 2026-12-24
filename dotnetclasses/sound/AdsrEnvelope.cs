using System.Diagnostics;
using Godot;
namespace Synth;

public class AdrsEnvelope
{
	public double attackSec;
	public double decaySec;
	public double releaseSec;	
	public double sustainAmplitude;
	public double startAmplitude;

	public AdrsEnvelope(
		double attackSec, double decaySec, double releaseSec, double sustainAmplitude , double startAmplitude = 1)
	{
		this.attackSec = Mathf.Max(attackSec, 0.0001);
		this.decaySec = Mathf.Max(decaySec, 0.0001);
		this.releaseSec = Mathf.Max(releaseSec, 0.0001);

		this.startAmplitude = startAmplitude;
		this.sustainAmplitude = sustainAmplitude;
	}

	public double getValue(double time, double timeOn, double timeOff, bool isOn, double prevAmp=0)
	{
		double amp = 0;
		double releaseAmp = 0;

		if (isOn)
		{
			double lifetime = time - timeOn;
			amp = getAmp(lifetime, prevAmp);
		}
		else
		{
			double lifetime = timeOff - timeOn;

			releaseAmp = getAmp(lifetime, prevAmp);
			amp = ((time - timeOff) / releaseSec) * (0 - releaseAmp) + releaseAmp;
		}
		if (amp <= 0)
		{
			amp = 0;
		}
		if (amp > Mathf.Max(startAmplitude, sustainAmplitude))
		{

		}
		return amp;

	}

	private double getAmp(double lifetime, double prevAmp)
	{
		if (lifetime <= attackSec)
		{
			return lifetime / attackSec * (startAmplitude - prevAmp ) + prevAmp;
		}

		if (lifetime > attackSec && lifetime <= attackSec + decaySec)
		{
			return ((lifetime - attackSec) / decaySec) * (sustainAmplitude - startAmplitude) + startAmplitude;
		}

		if (lifetime > (attackSec + decaySec))
		{
			return sustainAmplitude;
		}

		return 0;
	}
}