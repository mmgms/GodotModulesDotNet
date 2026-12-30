using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
namespace GenericUtils;

public static class NodeUtilities
{

	public static Aabb GetSceneLocalAabb(Node3D root)
	{
		Aabb currentAabb = new Aabb();
		if (root is MeshInstance3D)
		{
			var meshInstance = root as MeshInstance3D;
			Mesh mesh = meshInstance.Mesh;

			if (mesh != null)
			{
				Aabb meshAabb = mesh.GetAabb();
				currentAabb = currentAabb.Merge(meshAabb);
			}
		}
		foreach (var child in root.GetChildren())
		{
			currentAabb = currentAabb.Merge((child as Node3D).Transform * GetSceneLocalAabb(child as Node3D));
		}
		return currentAabb;
	}

	private static void FindChildrenRecursive(
		Node node,
		Func<Node, bool> filterCallback,
		List<Node> nodesCollected)
	{
		if (filterCallback(node))
		{
			nodesCollected.Add(node);
		}

		foreach (Node child in node.GetChildren())
		{
			FindChildrenRecursive(child, filterCallback, nodesCollected);
		}
	}

	// Collect all children recursively that satisfy a callback.
	public static List<Node> FindChildren(
		Node root,
		Func<Node, bool> filterCallback)
	{
		List<Node> nodesCollected = new List<Node>();
		FindChildrenRecursive(root, filterCallback, nodesCollected);
		return nodesCollected;
	}

	public static Vector2 getViewportSize(Node node)
	{
		var size = node.GetViewport().GetVisibleRect().Size;
		return size;
	}

	public static void SetLabelOverrideColor(Control label, Color color)
	{
		label.Set("theme_override_colors/font_color", color);
	}

	public static void SetProgressBarOverrideColor(ProgressBar progressBar, Color color)
	{
		var fill = (StyleBoxFlat)progressBar.Get("theme_override_styles/fill");
		fill.BgColor = color;
	}

}

public static class EnumerableUtils
{
	
	public static IEnumerable<(T First, T Second)> ConsecutivePairs<T>(
		IEnumerable<T> source)
	{
		using var enumerator = source.GetEnumerator();

		if (!enumerator.MoveNext())
			yield break;

		T previous = enumerator.Current;

		while (enumerator.MoveNext())
		{
			yield return (previous, enumerator.Current);
			previous = enumerator.Current;
		}
	}
}

public static class RandomUtils
{
	public static float range(Random random, float min, float max)
	{
		float value = random.NextSingle() * (max - min) + min;
		return value;
	}

	public static T PickRandom<T>(Random random, List<T> list)
	{
		return list[random.Next(list.Count)];
	}
}

public static class ListUtils
{
	public static void Shuffle<T>(Random random, List<T> list)
	{
		int n = list.Count;
		while (n > 1) {
			n--;
			int k = random.Next(n + 1);
			T value = list[k];
			list[k] = list[n];
			list[n] = value;
		}
	}
	public static IEnumerable<int> Interval(int a, int b)
	{
		return Enumerable.Range(a, b - a + 1);
	}

}

public static class CurveUtils
{
	
	public static Curve3D createCurveFromConsecutivePoints(List<Vector3> points)
	{
		var curve = new Curve3D();
		var i = 0;
		var pointDefinitions = new List<Vector3>();
		var ins = new Dictionary<int, Vector3>();
		var outs = new Dictionary<int, Vector3>();
		while (i < points.Count)
		{
			if (i == points.Count - 1)
			{
				pointDefinitions.Add(points[i]);
				break;
			}
			if (i + 2 < points.Count)
			{
				var a = points[i];
				var middle = points[i + 1];
				var b = points[i + 2];
				pointDefinitions.Add(a);
				outs[pointDefinitions.Count-1] = middle - a;

				ins[pointDefinitions.Count] = middle - b;

				i += 2;
				continue;
			}
			else
			{
				if (i + 1 < points.Count)
				{
					pointDefinitions.Add(points[i]);
					pointDefinitions.Add(points[i+1]);
					break;
				}
			}
			Debug.Assert(false);
		}

		foreach (var idx in Enumerable.Range(0, pointDefinitions.Count))
		{
			curve.AddPoint(pointDefinitions[idx]);
			if (ins.TryGetValue(idx, out Vector3 valIn))
			{
				curve.SetPointIn(idx, valIn);
			}
			if (outs.TryGetValue(idx, out Vector3 valOut))
			{
				curve.SetPointOut(idx, valOut);
			}
		}

		return curve;
	}
	public static (Vector3, Vector3) sampleRLPointAlongCurve(Curve3D curve3D, float width, float offset)
	{
		var transform = curve3D.SampleBakedWithRotation(offset);
		// DebugDraw3D.DrawGizmo(transform, null, false, 1000);

		var rpoint = transform.Origin + transform.Basis.X * width / 2;
		var lpoint = transform.Origin - transform.Basis.X * width / 2;

		return (rpoint, lpoint);
	}

	public static (Vector3, Vector3, Transform3D) sampleRLPointAlongCurveWithTranform(Curve3D curve3D, float width, float offset)
	{
		var transform = curve3D.SampleBakedWithRotation(offset);
		// DebugDraw3D.DrawGizmo(transform, null, false, 1000);

		var rpoint = transform.Origin + transform.Basis.X * width / 2;
		var lpoint = transform.Origin - transform.Basis.X * width / 2;

		return (rpoint, lpoint, transform);
	}

		public static List<Transform3D> sampleCurveTransformsTessellate(Curve3D curve)
	{
		var transforms = new List<Transform3D>();
		foreach (var point in curve.Tessellate())
		{
			var offset = curve.GetClosestOffset(point);
			transforms.Add(curve.SampleBakedWithRotation(offset));
		}
		return transforms;
	}

	public static List<Transform3D> sampleCurveTransformsTessellateEvenLength(Curve3D curve, float toleranceLength=0.2f)
	{
		var transforms = new List<Transform3D>();
		foreach (var point in curve.TessellateEvenLength(5, toleranceLength))
		{
			var offset = curve.GetClosestOffset(point);
			transforms.Add(curve.SampleBakedWithRotation(offset));
		}
		return transforms;
	}

	public static List<float> sampleProfileCurveUniform(Curve curve, int points, float maxVal)
	{
		var profileScale = new List<float>();
		foreach (var i in Enumerable.Range(0, points))
		{
			var point = curve.SampleBaked(i/((float)points)) * maxVal;
			profileScale.Add(point);
		}
		return profileScale;
	}

	public static List<Color> sampleColorGradientUniform(Gradient gradient, int points)
	{
		var colors = new List<Color>();
		foreach (var i in Enumerable.Range(0, points))
		{
			var col = gradient.Sample(i/((float)points));
			colors.Add(col);
		}
		return colors;

	}



}

public static class MeshGeneration
{
	public static ArrayMesh generateRamp(Vector3I size)
	{

		var st = new SurfaceTool();
		st.Begin(Mesh.PrimitiveType.Triangles);
		// front face

		st.AddVertex(Vector3.Zero);
		st.AddVertex(new Vector3(size.X, size.Z, 0));
		st.AddVertex(new Vector3(size.X, size.Z, size.Y));

		st.AddVertex(new Vector3(size.X, size.Z, size.Y));
		st.AddVertex(new Vector3(0, 0, size.Y));
		st.AddVertex(Vector3.Zero);

		//side faces

		st.AddVertex(Vector3.Zero);
		st.AddVertex(new Vector3(size.X, 0, 0));
		st.AddVertex(new Vector3(size.X, size.Z, 0));

		st.AddVertex(new Vector3(0, 0, size.Y));
		st.AddVertex(new Vector3(size.X, size.Z, size.Y));
		st.AddVertex(new Vector3(size.X, 0, size.Y));

		//back face

		st.AddVertex(new Vector3(size.X, 0, 0));
		st.AddVertex(new Vector3(size.X, size.Z, size.Y));
		st.AddVertex(new Vector3(size.X, size.Z, 0));

		st.AddVertex(new Vector3(size.X, size.Z, size.Y));
		st.AddVertex(new Vector3(size.X, 0, 0));
		st.AddVertex(new Vector3(size.X, 0, size.Y));


		st.Index();
		st.GenerateNormals();
		var mesh = st.Commit();
		return mesh;
	}
}

public static class Colors
{
	public static Color GetRandomColor(Random random)
	{
		float r = random.NextSingle();
		float g = random.NextSingle();
		float b = random.NextSingle();

		return new Color(r, g, b);
	}
	public static Color GetRandomColor(float saturation, float value, float alpha=1.0f)
	{
		float hue = GD.Randf();
		var color = Color.FromHsv(hue, saturation, value);
		color.A = alpha;
		return color;
	}
}

public static class Files
{
	public static String getFileNameOfResource(Resource resource)
	{
		return resource.ResourcePath.GetFile().Split(".")[0];
	}	
}

public static class Drawing
{
	public static void drawArrow(Node2D node, Vector2 from, Vector2 to, Color color, float width, float arrowLen, float arrowDeg)
	{
		node.DrawLine(from, to, color, width);
		node.DrawLine(to, to + to.DirectionTo(from).Rotated(Mathf.DegToRad(-arrowDeg)) * arrowLen, color, width );
		node.DrawLine(to, to + to.DirectionTo(from).Rotated(Mathf.DegToRad(arrowDeg))* arrowLen, color, width );
	}

	public static void drawRectAtIdx(CanvasItem item, Vector2 tileSize, Vector2I idx, Color color, bool filled=true)
	{
		var pos = MathUtils.Functions.GetCenteredPositionFromGridIdx(idx, tileSize);
		var rect = MathUtils.Functions.RectBetweenPoints(pos - tileSize /2, pos + tileSize /2);  
		item.DrawRect(rect, color, filled);
	}
}

public static class GraphSearchUtils
{
	public static List<T> FloodFill<T>(T start, Func<T, IEnumerable<T>> getNeighboursCb)
    {
        var connected = new List<T>();
        var visited = new HashSet<T>();
        var queue = new Queue<T>();

        queue.Enqueue(start);
        visited.Add(start);

        while (queue.Count > 0)
        {
            var elem = queue.Dequeue();
            connected.Add(elem);

            foreach (var neigh in getNeighboursCb(elem))
            {
                if (visited.Add(neigh))
                    queue.Enqueue(neigh);
            }
        }

        return connected;
    }

	public static List<T> AStar<T>(T start, T goal,
		Func<T, IEnumerable<T>> getNeighbours,
		EqualityComparer<T> nodesComparer,
		Func<T, T, float> computeCost,
		Func<T, T, float> estimateCost,
		Func<T, bool> isGoal = null,
		bool allowPartialPath = false)
	{
		var path = new List<T>();

		var openSet = new HashSet<T>(nodesComparer)
		{
			start
		};

		var cameFrom = new Dictionary<T, T>(nodesComparer);
		var gScore = new Dictionary<T, float>(nodesComparer)
		{
			[start] = 0.0f
		};

		var fScore = new Dictionary<T, float>(nodesComparer)
		{
			[start] = estimateCost(start, goal)
		};

		T closestNode = start;
		var shortestDistance = float.PositiveInfinity;

		while (openSet.Count > 0)
		{
			T current = openSet.MaxBy((x) => - fScore.GetValueOrDefault(x, float.PositiveInfinity));

			var distance = estimateCost(current, goal);

			if (distance < shortestDistance)
			{
				shortestDistance = distance;
				closestNode = current;
			}

			if ((isGoal != null && isGoal(current)) || nodesComparer.Equals(current, goal))
			{
				return ReconstructPath(cameFrom, current);
			}
			openSet.Remove(current);

			foreach (var neigh in getNeighbours(current))
			{
				var currentGScore = gScore.GetValueOrDefault(current, float.PositiveInfinity);

				var tentativeGScore = currentGScore + computeCost(current, neigh);

				var neighbourGScore = gScore.GetValueOrDefault(neigh, float.PositiveInfinity);

				if (tentativeGScore < neighbourGScore)
				{
					cameFrom[neigh] = current;
					gScore[neigh] = tentativeGScore;

					fScore[neigh] = tentativeGScore + estimateCost(neigh, goal);

					openSet.Add(neigh);
				}
			}
		}

		if (allowPartialPath)
		{
			var partialPath = ReconstructPath(cameFrom, closestNode);
			return partialPath;
		}

		return path;
	}
	private static List<T> ReconstructPath<T>(Dictionary<T, T> cameFrom, T current)
	{
		var path = new List<T> { current };

		while (cameFrom.TryGetValue(current, out var previous))
		{
			current = previous;
			path.Add(current);
		}

		path.Reverse();
		return path;
	}
}

public class DisjointSet<T>
{
    public List<T> Elements { get; set; } = new();

    public static List<DisjointSet<T>> FindDisjointSets(IEnumerable<T> arr, Func<T, IEnumerable<T>> getNeighboursCb)
    {
        var sets = new List<DisjointSet<T>>();
        var labeledElements = new Dictionary<T, int>();

        int currentSetTag = 0;

        foreach (var elem in arr)
        {
            if (labeledElements.ContainsKey(elem))
                continue;

            var connected = GraphSearchUtils.FloodFill<T>(elem, getNeighboursCb);

            foreach (var x in connected) labeledElements[x] = currentSetTag;

            currentSetTag++;
        }

        for (int i = 0; i < currentSetTag; i++)
        {
            sets.Add(new DisjointSet<T>
            {
                Elements = labeledElements
                    .Where(x => x.Value == i)
                    .Select(x => x.Key)
                    .ToList()
            });
        }

        return sets;
    }

    
}

public static class EnumUtil {
    public static IEnumerable<T> GetValues<T>() {
        return Enum.GetValues(typeof(T)).Cast<T>();
    }
}


public class Stat
{
	public delegate void Changed(float value);
	public event Changed OnChanged;
	public String name;
	public float value {get; private set; }
	public float maxValue {get;}

	private float baseValue;
	private float timeOut;
	private float timePassed;
	private bool shouldProcess;

	public Stat(float initialValue, float baseValue, float maxValue)
	{
		value = initialValue;
		this.baseValue = baseValue;
		this.maxValue  = maxValue;
	}

	public void increase(float amount)
	{
		value = Math.Clamp(value + amount, 0, maxValue);
		OnChanged?.Invoke(value);
	}

	public void forceValue(float val)
	{
		value = val;
		OnChanged?.Invoke(value);
	}

	public void increaseTemporary(float percent, float timeOut)
	{
		value = baseValue * (1 + percent);

		this.timeOut = timeOut;
		timePassed = 0;
		shouldProcess = true;

		OnChanged?.Invoke(value);
	}

	public void processTempChange(float delta)
	{
		if (!shouldProcess)
		{
			return;
		}
		timePassed += delta;
		if (timePassed > timeOut)
		{
			timePassed = 0;
			value = baseValue;
			OnChanged?.Invoke(value);
			shouldProcess = false;
		}
	}
}

public static class GridShapes
{
	public static float FPart(float x)
	{
		return x - MathF.Floor(x);
	}

	public static float RFPart(float x)
	{
		return 1.0f - FPart(x);
	}
	public static IEnumerable<Vector2I> circle(int radius)
	{
		var x = radius;
		var y = 0;
		var p = 1 - radius;
		List<Vector2I> quadrants = [new Vector2I(1, 1),new Vector2I(1, -1),new Vector2I(-1, 1),new Vector2I(-1, -1)];
		while (x >= y)
		{
			foreach (var quadrant in quadrants)
			{
				var j = quadrant.X;
				var k = quadrant.Y;
				yield return new Vector2I(j*x, k*y);
				yield return new Vector2I(k*y, j*x);
			}
			x -= (p > 0 ? 1 : 0); 
			y += 1;
			p += p > 0
					? 1 - 2 * x + 2 * y
					: 1 + 2 * y;
		}
	}


	public static IEnumerable<Vector2I> Line(Vector2 a, Vector2 b)
	{
		var x0 = a.X;
		var y0 = a.Y;
		var x1 = b.X;
		var y1 = b.Y;
		bool steep = MathF.Abs(y1 - y0) > MathF.Abs(x1 - x0);

		if (steep)
		{
			Swap(ref x0, ref y0);
			Swap(ref x1, ref y1);
		}

		if (x0 > x1)
		{
			Swap(ref x0, ref x1);
			Swap(ref y0, ref y1);
		}

		float dx = x1 - x0;
		float dy = y1 - y0;

		float gradient = dx == 0.0f ? 1.0f : dy / dx;

		// First endpoint
		float xEnd = MathF.Floor(x0);
		float yEnd = y0 + gradient * (xEnd - x0);
		float xGap = 1.0f - (x0 - xEnd);

		int xPixel1 = (int)xEnd;
		int yPixel1 = (int)MathF.Floor(yEnd);

		if (steep)
		{
			yield return new Vector2I(yPixel1, xPixel1);
			yield return new Vector2I(yPixel1 + 1, xPixel1);
		}
		else
		{
			yield return new Vector2I(xPixel1, yPixel1);
			yield return new Vector2I(xPixel1, yPixel1 + 1);
		}

		float interY = yEnd + gradient;

		// Second endpoint
		xEnd = MathF.Ceiling(x1);
		yEnd = y1 + gradient * (xEnd - x1);
		xGap = 1.0f - (xEnd - x1);

		int xPixel2 = (int)xEnd;
		int yPixel2 = (int)MathF.Floor(yEnd);

		if (steep)
		{
			yield return new Vector2I(yPixel2, xPixel2);
			yield return new Vector2I(yPixel2 + 1, xPixel2);
		}
		else
		{
			yield return new Vector2I(xPixel2, yPixel2);
			yield return new Vector2I(xPixel2, yPixel2 + 1);
		}

		// Main loop
		if (steep)
		{
			for (int x = xPixel1 + 1; x <= xPixel2 - 1; x++)
			{
				int y = (int)MathF.Floor(interY);

				yield return new Vector2I(y, x);
				yield return new Vector2I(y + 1, x);

				interY += gradient;
			}
		}
		else
		{
			for (int x = xPixel1 + 1; x <= xPixel2 - 1; x++)
			{
				int y = (int)MathF.Floor(interY);

				yield return new Vector2I(x, y);
				yield return new Vector2I(x, y + 1);

				interY += gradient;
			}
		}
	}

	private static void Swap(ref float a, ref float b)
	{
		(a, b) = (b, a);
	}
}

public static class VoxelUtils
{
	public static IEnumerable<Vector3I> getAllTilesInLine(
		Vector3 start,
		Vector3 end)
	{
		
		var (gx0, gy0, gz0) = (start.X, start.Y, start.Z);
		var (gx1, gy1, gz1) = (end.X, end.Y, end.Z);

		var gx0idx = (int)MathF.Floor(start.X);
		var gy0idx = (int)MathF.Floor(start.Y);
		var gz0idx = (int)MathF.Floor(start.Z);
		
		var gx1idx = (int)MathF.Floor(end.X);
		var gy1idx = (int)MathF.Floor(end.Y);
		var gz1idx = (int)MathF.Floor(end.Z);
		
		var sx = gx1idx > gx0idx ? 1 : gx1idx < gx0idx ? -1 : 0;
		var sy = gy1idx > gy0idx ? 1 : gy1idx < gy0idx ? -1 : 0;
		var sz = gz1idx > gz0idx ? 1 : gz1idx < gz0idx ? -1 : 0;
			
		var gx = gx0idx;
		var gy = gy0idx;
		var gz = gz0idx;
		
		//Planes for each axis that we will next cross
		var gxp = gx0idx + (gx1idx > gx0idx ? 1 : 0);
		var gyp = gy0idx + (gy1idx > gy0idx ? 1 : 0);
		var gzp = gz0idx + (gz1idx > gz0idx ? 1 : 0);
		
		//Only used for multiplying up the error margins
		var vx = gx1 == gx0 ? 1 : gx1 - gx0;
		var vy = gy1 == gy0 ? 1 : gy1 - gy0;
		var vz = gz1 == gz0 ? 1 : gz1 - gz0;
		
		//Error is normalized to vx * vy * vz so we only have to multiply up
		var vxvy = vx * vy;
		var vxvz = vx * vz;
		var vyvz = vy * vz;
		
		//Error from the next plane accumulators, scaled up by vx*vy*vz
		var errx = (gxp - gx0) * vyvz;
		var erry = (gyp - gy0) * vxvz;
		var errz = (gzp - gz0) * vxvy;
		
		var derrx = sx * vyvz;
		var derry = sy * vxvz;
		var derrz = sz * vxvy;

		var testEscape = 100;
		do {
			yield return new Vector3I(gx, gy, gz);
			
			if (gx == gx1idx && gy == gy1idx && gz == gz1idx) 
				yield break;

			//Which plane do we cross first?
			var xr = Math.Abs(errx);
			var yr = Math.Abs(erry);
			var zr = Math.Abs(errz);
			
			if (sx != 0 && (sy == 0 || xr < yr) && (sz == 0 || xr < zr)) {
				gx += sx;
				errx += derrx;
			}
			else if (sy != 0 && (sz == 0 || yr < zr)) {
				gy += sy;
				erry += derry;
			}
			else if (sz != 0) {
				gz += sz;
				errz += derrz;
			}

	//	} while (true);
		} while (testEscape -- >0);
	}
}