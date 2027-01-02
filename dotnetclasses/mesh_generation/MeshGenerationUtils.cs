using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public static class MeshGenerationUtils
{
	public class ExtrudeShape
	{
		public List<Vector2> verts = [];
		public List<Vector2> normals = [];
		public List<float> us = [];
		public List<int> lines = [];

		public static ExtrudeShape createCircle(int segments, float radius)
		{
			var shape = new ExtrudeShape();
			var infos = SpawnUtilities2D.GetCircleSpawnInfo(segments, Vector2.Zero, radius, 0, -1);
			foreach (var info in infos)
			{
				shape.verts.Add(info.Position);
				shape.normals.Add(info.LookDirection);
			}
			shape.verts.Add(infos[0].Position);
			shape.normals.Add(infos[0].LookDirection);
			var points = shape.verts.Count;
			shape.us = Enumerable.Range(0, points).Select((i) => i /((float)points-1)).ToList();
			foreach (var i in Enumerable.Range(0, points-1))
			{
				shape.lines.Add(i);
				shape.lines.Add(i+1);
			}

			return shape;
		}

	}

	public static Mesh generateExtrudedMeshWithProfileFunc(ExtrudeShape extrudeShape, 
		List<Transform3D> path, 
		Func<Vector2, Vector2> profileFunc=null, 
		Func<Vector2, Color> colorFunc=null
		)
	{
		int vertsInShape = extrudeShape.verts.Count;
		int segments = path.Count - 1;
		int edgeLoops = path.Count;
		int vertCount = vertsInShape * edgeLoops;
		int triCount = extrudeShape.lines.Count * segments;
		int triIndexCount = triCount * 3;

		var triangleIndices = new int[triIndexCount];
		var vertices = new Vector3[vertCount];
		var colors = new Color[vertCount];
		var normals = new Vector3[vertCount];
		var uvs = new Vector2[vertCount];
		var currLen = 0f;
		for (int i = 0; i < path.Count; i++)
		{
			if (i > 0)
			{
				currLen += path[i].Origin.DistanceTo(path[i-1].Origin);
			}
			int offset = i * vertsInShape;
			for (int j = 0; j < vertsInShape; j++)
			{
				int id = offset + j;
				var profileV = extrudeShape.verts[j];
				var iPerc = (float)i/path.Count;
				var angle = (float)j/(vertsInShape -  1)* Mathf.Tau;
				var coord = new Vector2(iPerc, angle);
				if (profileFunc != null)
				{
					profileV = profileFunc(coord);
				}
				var vertLocal = new Vector3(profileV.X, profileV.Y, 0);
				var normLocal = new Vector3(extrudeShape.normals[j].X, extrudeShape.normals[j].Y, 0);
				vertices[id] = path[i] * vertLocal;
				normals[id] = path[i].Basis * normLocal;
				var v = i /((float)edgeLoops);
				v = currLen;
				uvs[id] = new Vector2(extrudeShape.us[j], v);

				var vertexColor = Colors.Black;
				if (colorFunc != null)
				{
					vertexColor = colorFunc(coord);
				}
				colors[id] = vertexColor;
			}
		}

		int ti = 0;
		for (int i = 0; i < segments; i++)
		{
			int offset = i * vertsInShape;
			for (int l = 0; l < extrudeShape.lines.Count; l+=2)
			{

				int a = offset + extrudeShape.lines[l] + vertsInShape; 
				int b = offset + extrudeShape.lines[l]; 
				int c = offset + extrudeShape.lines[l+1]; 
				int d = offset + extrudeShape.lines[l+1] + vertsInShape; 
				triangleIndices[ti] = c; ti++;
				triangleIndices[ti] = b; ti++;
				triangleIndices[ti] = a; ti++;
				triangleIndices[ti] = a; ti++;
				triangleIndices[ti] = d; ti++;
				triangleIndices[ti] = c; ti++;
			}
		}


		var arrMesh = new ArrayMesh();
		Godot.Collections.Array arrays = [];
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = vertices;
		arrays[(int)Mesh.ArrayType.Color] = colors;
		arrays[(int)Mesh.ArrayType.Index] = triangleIndices;
		arrays[(int)Mesh.ArrayType.Normal] = normals;
		arrays[(int)Mesh.ArrayType.TexUV] = uvs;

		// Create the Mesh.
		arrMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);

		return arrMesh;

	}

	public static Mesh generateSphere(float radius = 1, int rings = 25, int radialSegments = 25,
		Func<Vector2, float> radiusFunc=null, 
		Func<Vector2, Color> colorFunc=null)

	{
		var triangleIndices = new List<int>();
		var vertices = new List<Vector3>();
		var colors = new List<Color>();
		var normals = new List<Vector3>();
		var uvs = new List<Vector2>();

		var thisRow = 0;
		var prevRow = 0;
		var point = 0;

		for (var i = 0; i < rings + 1; i ++)
		{
			var v = ((float) i) / rings;
			var w = Mathf.Sin(Mathf.Pi * v);
			var y = Mathf.Cos(Mathf.Pi * v);

			for (var j = 0; j < radialSegments + 1; j++)
			{
				var u = ((float)j) / radialSegments;
				var x = Mathf.Sin(u * Mathf.Tau);
				var z = Mathf.Cos(u * Mathf.Tau); 

				var r = radius;
				if (radiusFunc != null)
				{
					r = radiusFunc(new Vector2(u, v));
				}
				var vert = new Vector3(x * r * w, y * r, z * r * w);
				vertices.Add(vert);
				normals.Add(vert.Normalized());
				uvs.Add(new Vector2(u, v));

				var color = Colors.Black;
				if (colorFunc != null)
				{
					color = colorFunc(new Vector2(u, v));
				}
				colors.Add(color);

				point += 1;

				if (i > 0 && j > 0)
				{
					triangleIndices.Add(prevRow + j - 1);
					triangleIndices.Add(prevRow + j);
					triangleIndices.Add(thisRow + j - 1);

					triangleIndices.Add(prevRow + j);
					triangleIndices.Add(thisRow + j);
					triangleIndices.Add(thisRow + j - 1);
				}
			}

			prevRow = thisRow;
			thisRow = point;

		}

		var arrMesh = new ArrayMesh();
		Godot.Collections.Array arrays = [];
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
		arrays[(int)Mesh.ArrayType.Color] = colors.ToArray();
		arrays[(int)Mesh.ArrayType.Index] = triangleIndices.ToArray();
		arrays[(int)Mesh.ArrayType.Normal] = normals.ToArray();
		arrays[(int)Mesh.ArrayType.TexUV] = uvs.ToArray();

		// Create the Mesh.
		arrMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);

		return arrMesh;
	}

}