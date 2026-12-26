using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;

public class Song
{
	public class NoteInfo
	{
		public String name;
		public double start;
		public double duration;
		public double hz;
		public int instrumentId;
	}

	public class NoteCommand
	{
		public enum Type {Play, Stop}
		public String noteName;
		public Type type;
		public double timestamp;
		public double duration;
		public double hz;
		public int instrument;

	}

	public class Sequencer
	{
		private int nBeats;
		private int nSubBeats;
		private double tempo;
		private double beatTime;
		private int currentBeat;
		private int totalBeats;
		private double accumulate;
		private double lastTime;
		public Action<NoteCommand> executeCommand;

		private class Channel
		{
			public String beat;
			public int instrumentId;
			public double hz;
		}

		private List<Channel> channels = [];

		public Sequencer(double tempo, int beats=4, int subbeats=4)
		{
			this.nBeats = beats;
			this.nSubBeats = subbeats;
			this.tempo = tempo;
			beatTime = (60d / tempo) / (double)nSubBeats;
			currentBeat = 0;
			totalBeats = nSubBeats * nBeats;
			accumulate = 0;
		}

		public void setExecuteCommand(Action<NoteCommand> executeCommand)
		{
			this.executeCommand = executeCommand;
		}

		public void addChannel(int instrumentId, String beat, double hz)
		{
			channels.Add(new Channel
			{
				beat = beat,
				instrumentId = instrumentId,
				hz = hz
			});
		}

		public void update(double time)
		{
			var elapsedTime = time - lastTime;
			lastTime = time;
			accumulate += elapsedTime;
			while(accumulate >= beatTime)
			{
				accumulate -= beatTime;
				currentBeat += 1;
				if(currentBeat >= totalBeats)
				{
					currentBeat = 0;
				}

				int c = 0;
				foreach (var channel in channels)
				{

					// GD.Print($" Beat: {currentBeat} at {time}");
					if (channel.beat[currentBeat] == 'X')
					{
						executeCommand(new NoteCommand
						{
							type = NoteCommand.Type.Play,
							instrument = channel.instrumentId,
							timestamp = time,
							hz = channel.hz
						});
					}
					c += 1;
				}
			}

		}
	}

	public List<NoteInfo> noteInfos = [];

	public List<NoteCommand> noteCommands = [];

	public List<Sequencer> sequencers = [];

	public Action<NoteCommand> executeCommand;

	public Song(Action<NoteCommand> executeCommandAction)
	{
		executeCommand = executeCommandAction;
	}

	public void addNote(int instrumentid, double start, double duration, double hz, string name="")
	{
		var noteInfo = new NoteInfo
		{
			name = name,
			start = start,
			duration = duration,
			hz = hz,
			instrumentId = instrumentid
		};

		noteInfos.Add(noteInfo);
	}

	public void addSequencer(Sequencer sequencer)
	{
		sequencers.Add(sequencer);
		sequencer.executeCommand = executeCommand;
	}

	public void commit()
	{
		foreach (var note in noteInfos)
		{
			noteCommands.Add(new NoteCommand
			{
				type = NoteCommand.Type.Play,
				noteName = note.name,
				timestamp = note.start,
				duration = note.duration,
				hz = note.hz,
				instrument = note.instrumentId
			});

			noteCommands.Add(new NoteCommand
			{
				type = NoteCommand.Type.Stop,
				noteName = note.name,
				timestamp = note.start + note.duration - 0.001,
				hz = note.hz,
				instrument = note.instrumentId
			});
		}

		noteCommands.Sort((a, b) =>
		{
			if (a.timestamp > b.timestamp)
			{
				return 1;
			}
			if (b.timestamp > a.timestamp)
			{
				return -1;
			}
			return 0;
		});

		foreach (var comm in noteCommands)
		{
			GD.Print($"{comm.type}, {comm.noteName}, {comm.timestamp}, {comm.duration}");
		}
		GD.Print($"Num of Notes {(float)noteCommands.Count/2}");
	}

	private int currCommIdx = 0;
	public void update(double time)
	{
		foreach (var sequencer in sequencers)
		{
			sequencer.update(time);
		}

		if (currCommIdx >= noteCommands.Count)
		{
			return;
		}

		while (true)
		{
			if (noteCommands[currCommIdx].timestamp <= time)
			{
				executeCommand(noteCommands[currCommIdx]);
			}
			else
			{
				break;
			}
			currCommIdx += 1;
			if (currCommIdx >= noteCommands.Count)
			{
				break;
			}
		}


	}
	public void addMelody(int instrument, String melody, double bpm, int beats, int subbeats, int octaveShift=0)
	{
		var song = this;
		var noteUtils = new NoteUtils();
		double beatDuration = 60d / bpm / subbeats;

		double currentTime = 0;	
		string currentNote = null;
		double currentHz = 0;
		double currentNoteDuration = 0;
		double currentNoteStart = 0;
		foreach (var c in melody)
		{
			if (char.IsWhiteSpace(c))
			{
				continue;
			}
			if (char.IsNumber(c))
			{
				Debug.Assert(currentNote != null);
				currentHz = noteUtils.getFrequencyPerNote(currentNote, int.Parse(c.ToString()) - 4 + octaveShift);
				continue;
			}
			if (c == '#')
			{
				Debug.Assert(currentNote != null);
				currentNote = currentNote + c;
				currentHz = noteUtils.getFrequencyPerNote(currentNote, octaveShift);
				continue;
			}
			if (c == '-')
			{
				Debug.Assert(currentNote != null);
				currentNoteDuration += beatDuration;
				currentTime += beatDuration;
				continue;
			}
			if (c == '.')
			{
				if (currentNote != null)
				{
					song.addNote(instrument, currentNoteStart, currentNoteDuration, currentHz, currentNote);
					currentNote = null;
				}
				currentTime += beatDuration;
				continue;
			}
			// char is note
			if (currentNote != null)
			{
				song.addNote(instrument, currentNoteStart, currentNoteDuration, currentHz, currentNote);
			}
			currentNote = c.ToString();
			currentHz = noteUtils.getFrequencyPerNote(currentNote, octaveShift);
			currentNoteStart = currentTime;
			currentNoteDuration = beatDuration;

			currentTime += beatDuration;

		}
		if (currentNote != null)
		{
			song.addNote(instrument, currentNoteStart, currentNoteDuration, currentHz, currentNote);
			currentNote = null;
		}

	}
}