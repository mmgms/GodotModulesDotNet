using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Godot;

public static class ImageGenerator
{
	public struct Command
	{
		public enum Type {Line, Circle, Polygon}
		public Type type;
		public float outlineWidth;
		public Color outlineColor;
		public Color fillColor; 
		public Vector2 point1;
		public Vector2 point2; 
		public float radius;
		public List<Vector2> polygonPoints;
	}

	public static Command getLineCommand(Vector2 from, Vector2 to, Color color, float width)
	{
		return new Command
		{
			type = Command.Type.Line,
			point1 = from,
			point2 = to,
			outlineColor = color,
			outlineWidth = width 
		};
	}
	public static Command getCircleCommand(Vector2 center, float radius, Color fillColor, Color outlineColor, float outlineWidth)
	{
		return new Command
		{
			type = Command.Type.Circle,
			point1 = center,
			radius = radius,
			outlineColor = outlineColor,
			outlineWidth = outlineWidth,
			fillColor = fillColor, 
		};
	}
	public static Command getRectCommand(Vector2 position, Vector2 size, Color fillColor, Color outlineColor, float outlineWidth)
	{
		var points = new List<Vector2>();
		points.Add(position);
		points.Add(position + size * Vector2.Right);
		points.Add(position + size);
		points.Add(position + size * Vector2.Down);

		return new Command
		{
			type = Command.Type.Polygon,
			outlineColor = outlineColor,
			outlineWidth = outlineWidth,
			fillColor = fillColor, 
			polygonPoints = points
		};
	}
	public static Command getPolygonCommand(List<Vector2> points, Color fillColor, Color outlineColor, float outlineWidth)
	{
		return new Command
		{
			type = Command.Type.Polygon,
			outlineColor = outlineColor,
			outlineWidth = outlineWidth,
			polygonPoints = points,
			fillColor = fillColor 
		};

	}

	public static Image create(List<Command> commands, Vector2I size)
	{
		var buffer = new Color[size.X, size.Y];

		foreach (var comm in commands)
		{
			if (comm.polygonPoints != null)
			{
				foreach (var i in Enumerable.Range(0, comm.polygonPoints.Count))
				{
					comm.polygonPoints[i] *= size;
				}
			}
		}

		foreach (var x in Enumerable.Range(0, buffer.GetLength(0)))
		{
			foreach (var y in Enumerable.Range(0, buffer.GetLength(0)))
			{
				foreach (var command in commands)
				{
					switch(command.type)
					{
						case Command.Type.Line:
						line(x, y, buffer, command, size);
						break;
						case Command.Type.Circle:
						circle(x, y, buffer, command, size);
						break;
						case Command.Type.Polygon:
						polygon(x, y, buffer, command, size);
						break;
					}
				}
			}
		}

		var bufferSpan = MemoryMarshal.CreateSpan(ref buffer[0, 0], buffer.Length);
		var data = MemoryMarshal.AsBytes(bufferSpan);

		var image = Image.CreateFromData(size.X, size.Y, false, Image.Format.Rgbaf, data);
		return image;
		
	}

	private static void line(int x, int y, Color[,] buffer, Command command, Vector2 size)
	{
		var pixel = new Vector2I(x, y);
		var distance = MathUtils.Functions.distanceFromSegment(pixel, command.point1 * size, command.point2 * size);
		var lineW = command.outlineWidth/2;
		var targetColor = command.outlineColor with {A = 0};
		var w = Mathf.Clamp(distance/lineW, 0, 1);
		if (w < 1)
		{
			buffer[x, y] = command.outlineColor.Lerp(targetColor, w);
		}
	}
	private static void circle(int x, int y, Color[,] buffer, Command command, Vector2 size)
	{
		var pixel = new Vector2(x, y);
		var distanceFromCenter = pixel.DistanceTo(command.point1 * size);
		var targetFillColor = command.fillColor with {A = 0};
		var wFill = Mathf.Clamp(distanceFromCenter/(command.radius * size.X), 0, 1);
		if (wFill < 1)
		{
			buffer[x, y] = command.fillColor.Lerp(targetFillColor, wFill);
		}

		var distanceFromOutline = Mathf.Abs(command.radius * size.X - distanceFromCenter);
		var targetOutlineColor = command.outlineColor with {A = 0};
		var wOutline = Mathf.Clamp(distanceFromOutline/(command.outlineWidth/2), 0, 1);
		if (wOutline < 1)
		{
			buffer[x, y] = command.outlineColor.Lerp(targetOutlineColor, wOutline);
		}
	}

	private static void polygon(int x, int y, Color[,] buffer, Command command, Vector2 size)
	{
		var pixel = new Vector2(x, y);
		var distanceFromBorder = sdPolygon(pixel, command.polygonPoints);

		var targetFillColor = command.fillColor with {A = 0};
		if (distanceFromBorder < 0)
		{
			buffer[x, y] = command.fillColor.Lerp(targetFillColor, distanceFromBorder);
		}

		var lineW = command.outlineWidth/2;
		var wOutline = Mathf.Clamp(Mathf.Abs(distanceFromBorder/lineW), 0, 1);
		var targetOutlineColor = command.outlineColor with {A = 0};
		if (wOutline < 1)
		{
			buffer[x, y] = command.outlineColor.Lerp(targetOutlineColor, wOutline);
		}
	}

	//https://www.shadertoy.com/view/wdBXRW
	private static float sdPolygon(Vector2 p, List<Vector2> v)
	{
		int num = v.Count;

		float d = (p-v[0]).Dot(p-v[0]);
		float s = 1.0f;
		for( int i=0, j=num-1; i<num; j=i, i++ )
		{
			// distance
			Vector2 e = v[j] - v[i];
			Vector2 w =    p - v[i];
			Vector2 b = w - e*Mathf.Clamp( w.Dot(e)/e.Dot(e), 0.0f, 1.0f );
			d = Mathf.Min( d, b.Dot(b));

			// winding number from http://geomalgorithms.com/a03-_inclusion.html
			Vector3I cond = new Vector3I( 
				p.Y >= v[i].Y ? 1 : 0, 
				p.Y <  v[j].Y ? 1 : 0,
				e.X*w.Y>e.Y*w.X ? 1 : 0 );

			if( (cond.X == 1 && cond.Y == 1 && cond.Z == 1) || (cond.X == 0 && cond.Y == 0 && cond.Z == 0) )
			{
				s=-s;
			}
		}
		
		return s * Mathf.Sqrt(d);
	}

}