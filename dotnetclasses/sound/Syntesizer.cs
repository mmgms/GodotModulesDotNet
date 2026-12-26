using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Synth;

public interface IInstrument
{
	public (double, bool) sound(double time, Note note);
}
public class Note
{
	public bool isOn;
	public double timeStampOn;
	public double timeStampOff;
	public int instrumentId;
	public double hz;
	public bool active;

}

public class Syntesizer
{
	public List<Note> notes = [];
	Dictionary<int, IInstrument> instruments = [];

	int currInstrId = 0;

	public int addInstrument(IInstrument instrument)
	{
		var id = currInstrId;
		instruments[id] = instrument;
		currInstrId += 1;
		return id;
	}

	public double sound(double time)
	{
		double mixedOut = 0;
		foreach (var note in notes)
		{
			var (sound, noteFinished) = instruments[note.instrumentId].sound(time, note);
			if (Mathf.IsNaN(sound))
			{

			}
			mixedOut += sound;
			if (noteFinished)
			{
				note.active = false;
			}
		}

		notes.RemoveAll((x) => !x.active);

		return mixedOut;
	}

	public void playNote(double hz, double timeStamp, double duration, int instrumentId)
	{
		var note = notes.Find((x) => x.instrumentId == instrumentId && Mathf.IsEqualApprox(x.hz, hz));
		if (note != null)
		{
			//GD.Print($"Playing again {hz} at {timeStamp}");
			note.active = true;
			note.timeStampOn = timeStamp;
			note.isOn = true;

			return;
		}
		//GD.Print($"Playing {hz} at {timeStamp}");
		notes.Add(new Note
		{
			isOn = true,
			hz = hz,
			instrumentId = instrumentId,
			timeStampOn = timeStamp,
			timeStampOff = timeStamp + duration,
			active = true
		});
	}
	
	public void stopNote(double hz, int instrument, double timeStamp)
	{
		var note = notes.Find((x) => x.instrumentId == instrument && Mathf.IsEqualApprox(x.hz, hz));
		if (note != null)
		{
			//GD.Print($"Stop Playing {hz} at {timeStamp}");
			note.timeStampOff = timeStamp;
			note.isOn = false;
		}
		else
		{
			//GD.Print($"failed Stop Playing {hz} at {timeStamp}");
		}
	}

}