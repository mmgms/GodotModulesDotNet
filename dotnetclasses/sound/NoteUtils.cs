using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public class NoteUtils
{
	
	public float baseFreq = 440;
	public List<String> notes;
	public NoteUtils()
	{
		notes = ["A", "A#", "B","C", "C#", "D", "D#","E","F", "F#","G", "G#"];
	}

	public IEnumerable<int> getMinorScalePattern(bool includeFund)
	{
		if (includeFund)
		{
			yield return 0;
		}
		yield return 2;
		yield return 1;
		yield return 2;
		yield return 2;
		yield return 1;
		yield return 2;
		yield return 2;
	}
	public IEnumerable<int> getMajorScalePattern(bool includeFund)
	{
		if (includeFund)
		{
			yield return 0;
		}
		yield return 2;
		yield return 2;
		yield return 1;
		yield return 2;
		yield return 2;
		yield return 2;
		yield return 1;
	}
	public IEnumerable<int> getChordPattern(List<int> offsets, int from, int notes)
	{
		var curr = offsets.Take(from).Aggregate(0, (curr, x) => curr + x);
		yield return curr; 
		foreach (var i in Enumerable.Range(0, notes-1))
		{
			var nextOff = offsets[Mathf.Wrap(from + i * 2, 0, offsets.Count)];
			var nextOff1 = offsets[Mathf.Wrap(from + i * 2 + 1, 0, offsets.Count)];
			yield return nextOff + nextOff1;
		}
	}
	public IEnumerable<int> getMajorChordPattern( int from, int notes)
	{
		return getChordPattern(getMajorScalePattern(false).ToList(), from, notes);
	}
	public IEnumerable<int> getMinorChordPattern( int from, int notes)
	{
		return getChordPattern(getMinorScalePattern(false).ToList(), from, notes);
	}

	public IEnumerable<(String, int)> getScale(String from,  IEnumerable<int> pattern, int octave=0)
	{
		var current = notes.FindIndex((x) => x == from);
		var currAbs = current;
		var octaveOffset = 0;
		foreach (var offset in pattern)
		{
			current = Mathf.Wrap(current + offset, 0, notes.Count);
			currAbs += offset;
			octaveOffset = (int) Mathf.Floor(currAbs / notes.Count);
			yield return (notes[current], octave + octaveOffset);
		}
	}
	public IEnumerable<(String, int)> getMajorScale(String from, int octave=0)
	{
		return getScale(from, getMajorScalePattern(true), octave);
	}
	public IEnumerable<(String, int)> getMajorChord(String from, int offset = 1, int octave=0, int notes = 3)
	{
		return getScale(from, getMajorChordPattern(offset-1, notes), octave);
	}
	public IEnumerable<(String, int)> getMinorChord(String from, int offset = 1, int octave=0, int notes = 3)
	{
		return getScale(from, getMinorChordPattern(offset-1, notes), octave);
	}
	public IEnumerable<(String, int)> getMinorScale(String from, int octave=0)
	{
		return getScale(from, getMinorScalePattern(true), octave);
	}
	public IEnumerable<(String, int )> getChord(List<(String, int )> scale, int offset=0)
	{
		yield return scale[0];
		yield return scale[2];
		yield return scale[4];
	}

	public float getFrequencyPerNote(String note, int octave=0)
	{
		return calculateFrequency(notes.FindIndex((x) => x == note), notes.Count, baseFreq * Mathf.Pow(2, octave) );
	}

	private float calculateFrequency(int noteIdx, int noteCount, float baseFrequency)
	{
		float ratio = Mathf.Pow(2, 1f/noteCount);
		return baseFrequency * Mathf.Pow(ratio, noteIdx);
	}
}