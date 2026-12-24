using System;
using Godot;

namespace Synth.SimpleFilters;

public class Filter
{
	public enum Mode {LowPass, HighPass, BandPass}
	private double cutoff = 0.99;
	private double resonance = 0;
	private Mode mode;
	private double buf0;
	private double buf1;

	private double feedbackAmount;

	public Filter(Mode mode, double cutoff, double resonance)
	{
		this.mode = mode;
		this.cutoff = Mathf.Clamp(cutoff, 0.01, 0.99);
		this.resonance = resonance;
		calculateFeedbackAmount();
	}

	public void updateParameters(double cutoff, double resonance)
	{
		this.cutoff = Mathf.Clamp(cutoff, 0.01, 0.99);
		this.resonance = resonance;
		calculateFeedbackAmount();
	}

	private void calculateFeedbackAmount()
	{
		feedbackAmount = resonance + resonance/(1-cutoff);
	}

	public double process (double inputVal)
	{
		buf0 += cutoff * (inputVal - buf0 + feedbackAmount * (buf0 - buf1));
		buf1 += cutoff * (buf0 - buf1);
		switch(mode)
		{
			case Mode.LowPass:
			return buf1;
			case Mode.HighPass:
			return inputVal - buf0;
			case Mode.BandPass:
			return buf0 - buf1;
		}
		return 0;
	}
}