using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;

public class BodyPart
{
	public Mesh mesh;
	public Vector3 size;
	public Vector3 meshOffset;
}

public class BodyPartInfo
{
	public Node3D node;
	public MeshInstance3D meshInstance;
	public Node3D parent;
	public Transform3D originalLocalTransform;
	public BodyPart bodyPart;

	public RigidBody3D rb;
	public List<int> childrenIds = [];
}

public class CharacterBuilder
{
	public Node3D root;
	public BodyPartInfo rootBodyPart;

	public Node3D ragdollParent;
	public Node3D ragdollRbsParents;
	public Node3D ragdollLinksParents;

	public List<BodyPartInfo> bodyPartInfos = [];

	public int hipId = -1;
	public int upperRightLegId = -1;
	public int lowerRightLegId = -1;
	public int upperLeftLegId = -1;
	public int lowerLeftLegId = -1;

	public int upperRightArmId = -1;
	public int lowerRightArmId = -1;
	public int upperLeftArmId = -1;
	public int lowerLeftArmId = -1;
	public int leftFeetId = -1;
	public int rightFeetId = -1;
	public int headId = -1;
	public int neckId = -1;
	public int torsoId = -1;

	public int createRoot(Node3D parent, BodyPart bodyPart)
	{
		root = new Node3D();

		var meshInstance = new MeshInstance3D();
		meshInstance.Mesh = bodyPart.mesh;
		root.AddChild(meshInstance);
		meshInstance.Position = bodyPart.meshOffset;
		parent.AddChild(root);

		bodyPartInfos.Add(new BodyPartInfo{
			node = root, 
			bodyPart=bodyPart,
			meshInstance = meshInstance,
			originalLocalTransform = root.Transform
		});

		rootBodyPart = bodyPartInfos.Last();

		return bodyPartInfos.Count-1;
	}
	
	public int attachLimb(int parentId, BodyPart bodyPart, Transform3D localTransform)
	{
		var child = new Node3D();
		var parent = bodyPartInfos[parentId].node;
		parent.AddChild(child);
		child.Transform = localTransform;

		var meshInstance = new MeshInstance3D();
		meshInstance.Mesh = bodyPart.mesh;
		meshInstance.Position = bodyPart.meshOffset;
		child.AddChild(meshInstance);

		bodyPartInfos.Add(new BodyPartInfo{
			node = child,
			parent = parent, 
			bodyPart=bodyPart,
			meshInstance = meshInstance,
			originalLocalTransform = child.Transform});
		
		bodyPartInfos[parentId].childrenIds.Add(bodyPartInfos.Count-1);

		return bodyPartInfos.Count-1;
	}

	public async Task createRagdollAsync(Node3D parent, uint layer, uint staticLayer, List<int> ignoreIds=null)
	{
		await createRbAndJoints(parent, layer, staticLayer, ignoreIds);
	}

	private class JointCreationInfo
	{
		public RigidBody3D bodyFrom;
		public RigidBody3D bodyTo;
		public Joint3D joint;
	}

	private async Task createRbAndJoints(Node3D parent, uint layer, uint staticLayer, List<int> ignoreIds=null)
	{
		var jointList = new List<JointCreationInfo>();
		ragdollParent = new Node3D();
		parent.AddChild(ragdollParent);
		ragdollParent.Transform = root.Transform;
		// ragdollParent.TopLevel = true;

		ragdollRbsParents = new Node3D();
		ragdollParent.AddChild(ragdollRbsParents);

		ragdollLinksParents = new Node3D();
		ragdollParent.AddChild(ragdollLinksParents);

		await addRbAsync(rootBodyPart, layer, staticLayer, Transform3D.Identity,  jointList, ignoreIds != null ? ignoreIds : []);

		var tree = root.GetTree();  
		await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

		foreach (var jointinfo in jointList)
		{
			var joint = jointinfo.joint;
			joint.NodeA = jointinfo.bodyFrom.GetPath();
			joint.NodeB = jointinfo.bodyTo.GetPath();
			jointinfo.bodyTo.AddChild(joint);
		}
	}

	private async Task<RigidBody3D> addRbAsync(BodyPartInfo info, uint layer, uint staticLayer, 
		Transform3D parentTransform, List<JointCreationInfo> joints, List<int> ignoreIds)
	{
		var rb = new RigidBody3D();
		rb.CollisionLayer = layer;
		rb.CollisionMask = layer | staticLayer;
		var collision = new CollisionShape3D();
		collision.Disabled = true;
		
		rb.AddChild(collision);
		var shape = new BoxShape3D();
		shape.Size = info.bodyPart.mesh.GetAabb().Size;
		collision.Shape = shape;
		collision.Position = info.bodyPart.meshOffset;
		rb.Freeze = true;

		ragdollRbsParents.AddChild(rb);

		info.rb = rb;

		var tree = root.GetTree();  
		await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

		var myTransform = parentTransform * info.originalLocalTransform;

		info.rb.GlobalTransform = myTransform;

		foreach (var childId in info.childrenIds)
		{
			if (ignoreIds.Contains(childId))
			{
				continue;
			}
			var child = bodyPartInfos[childId];
			var childRb = await addRbAsync(child, layer, staticLayer, myTransform, joints, ignoreIds);
			
			var joint = new Generic6DofJoint3D();
			joint.ExcludeNodesFromCollision = true;

			// ragdollLinksParents.AddChild(joint);
			joints.Add(new JointCreationInfo
			{
				joint = joint,
				bodyFrom = rb,
				bodyTo = childRb
			});

			// var jointTransform = myTransform * child.originalLocalTransform;
			// joint.Transform = jointTransform;

			// DebugDraw3D.DrawGizmo(jointTransform, null, false, 1000);
			// await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

			joint.SetParamX(Generic6DofJoint3D.Param.AngularLowerLimit, Mathf.DegToRad(-45));
			joint.SetParamX(Generic6DofJoint3D.Param.AngularUpperLimit, Mathf.DegToRad(0));

		}

		return rb;
	}

	public void setRagdollToMeshes()
	{
		foreach (var info in bodyPartInfos)
		{
			if (info.rb == null)
			{
				continue;
			}
			info.rb.GlobalTransform = info.node.GlobalTransform;
		}
	}

	public void activateRagdoll()
	{
		ragdollParent.TopLevel = true;
		foreach (var info in bodyPartInfos)
		{
			if (info.rb == null)
			{
				continue;
			}
			(info.rb.GetChild(0) as CollisionShape3D).SetDeferred(CollisionShape3D.PropertyName.Disabled, false);
			info.rb.Freeze = false;
		}
	}

	public void deactivateRagdoll()
	{
		foreach (var info in bodyPartInfos)
		{
			if (info.rb == null)
			{
				continue;
			}
			(info.rb.GetChild(0) as CollisionShape3D).SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
			info.rb.Freeze = true;
		}
	}

	public void setMeshesToRagdoll()
	{
		foreach (var info in bodyPartInfos)
		{
			if (info.rb == null)
			{
				continue;
			}
			info.node.GlobalTransform = info.rb.GlobalTransform;
		}
	}
	public void resetBodyPartsOriginalTransforms(float weight)
	{
		foreach (var info in bodyPartInfos)
		{
			info.node.Transform = info.node.Transform.InterpolateWith(info.originalLocalTransform, weight);
		}
	}

	public Node3D getNode(int boneId)
	{
		return bodyPartInfos[boneId].node;
	}
	public BodyPartInfo getInfo(int boneId)
	{
		return bodyPartInfos[boneId];
	}

	public void moveToTarget(int bone1, int bone2, Vector3 targetPositionGlobalSpace, Vector3 polePositionGlobalSpace)
	{
		var info1 = bodyPartInfos[bone1];
		var info2 = bodyPartInfos[bone2];
		var pole = polePositionGlobalSpace; 

		var (a, b) = TwoBoneIK.solve(
			info1.parent.GlobalTransform * info1.originalLocalTransform, 
			info2.originalLocalTransform, 
			info2.bodyPart.size.Z,
			targetPositionGlobalSpace,
			pole
			);
		
		info1.node.GlobalTransform = a;
		info2.node.Transform = b;

	}

	public void moveBoneLocal(int id, Vector3 offset)
	{
		var info = bodyPartInfos[id];
		info.node.Position = info.originalLocalTransform.Origin + offset;
	}

	public void setBoneLocalBasis(int id, Basis basis)
	{
		var info = bodyPartInfos[id];
		info.node.Basis = info.originalLocalTransform.Basis *  basis;
	}
	public void setBoneGlobalBasis(int id, Basis basis)
	{
		var info = bodyPartInfos[id];
		info.node.GlobalBasis = basis;
	}

	public class HumanoidParameters
	{
		public float height = 2f;
		public float width = 2f;
		public float depth = 0.1f;

		public float lTorsoHipPerc = 0.25f;
		public float lLegsPerc = 0.6f;
		public float lHeadNeckPerc {get {return 1 - lTorsoHipPerc -  lLegsPerc;}}

		public float lHipPerc = 0.2f;
		public float lTorsoPerc {get {return 1 - lHipPerc;}}
		public float lUpperLegperc = 0.5f;
		public float lLowerLegperc {get {return 1 - lUpperLegperc;}}
		public float lNeckPerc {get {return 1 - lHeadperc;}}
		public float lHeadperc = 0.8f;

		public float wArmsPerc = 0.8f;
		public float whipPerc {get {return 1 - wArmsPerc;}}

		public float lUpperArmPerc = 0.5f;
		public float lLowerArmPerc {get {return 1 - lUpperArmPerc;}}

		public float hipWidth {get {return width * whipPerc;}}
		public float hipLength {get {return height * lTorsoHipPerc * lHipPerc;}}
		public float hipDepth {get {return depth;}}
		public float upperLegLength {get {return height * lLegsPerc * lUpperLegperc;}}
		public float upperLegSize {get {return hipWidth * 0.25f;}}
		public float torsoWidth {get {return hipWidth * 0.9f;}}
		public float torsoDepth {get {return hipDepth * 0.8f;}}

		public float torsoLength {get {return height * lTorsoHipPerc * lTorsoPerc;}}
		public float lowerLegLength {get {return height * lLegsPerc * lLowerLegperc;}}
		public float lowerLegSize {get {return upperLegSize * 0.8f;}}
		public float upperArmLength {get {return width * wArmsPerc * lUpperArmPerc/2;}}
		public float upperArmSize {get {return torsoLength * 0.2f;}}
		public float lowerArmLength {get {return width * wArmsPerc * lLowerArmPerc/2;}}
		public float lowerArmSize {get {return upperArmSize * 0.8f;}}
		public float neckLength {get {return height * lHeadNeckPerc * lNeckPerc;}}
		public float neckWidth {get {return headWidth * 0.5f;}}
		public float neckDepth {get {return headDepth * 0.5f;}}
		public float headLength {get {return height * lHeadNeckPerc * lHeadperc;}}
		public float headWidth {get {return torsoWidth * 0.4f;}}
		public float headDepth {get {return torsoDepth * 0.3f;}}

		public float feetHeightPerc = 0.1f;
		public float feetHeight {get {return feetHeightPerc * lowerLegLength;}}
		public float feetLengthPerc = 0.3f;
		public float feetLength {get {return feetLengthPerc * lowerLegLength;}}
		public float handLengthPercOfLowerArm = 0.2f;
		public float handLength {get {return lowerArmLength * handLengthPercOfLowerArm;}}
		public float handWidthPerc = 1f;
		public float handWidth {get {return handWidthPerc * lowerArmSize;}}
		public float handDepthPerc = 0.25f;
		public float handDepth {get {return handDepthPerc * lowerArmSize;}}

		public float upperFingerLengthPerc = 0.5f;
		public float lowerFingerLengthPerc = 0.5f;
		public float upperFingerLength {get {return upperFingerLengthPerc * handLength;}}
		public float lowerFingerLength {get {return lowerFingerLengthPerc * handLength;}}
		public float fingerSizePerc = 1f;
		public float fingerSize {get {return fingerSizePerc * handDepth;}}

		public HumanoidParameters(float height=2.1f, float width=3, float depth=0.3f)
		{
			this.height = height;
			this.width = width;
			this.depth = depth;
		}

		public float getComHeight()
		{
			return upperLegLength + lowerLegLength;
		}

	}

	public static CharacterBuilder buildHumanoid(Node3D parent, HumanoidParameters parameters)
	{

		var characterBuilder = new CharacterBuilder();
		var hipMesh = new BoxMesh{Size = new Vector3(parameters.hipWidth, parameters.hipLength, parameters.hipDepth)}; 
		var hip = characterBuilder.createRoot(parent, new BodyPart
		{
			mesh = hipMesh,
			size = hipMesh.Size
			
		});
		characterBuilder.hipId = hip;

		foreach (var offset in new List<Vector3>{Vector3.Left, Vector3.Right})
		{
			var upperLegMesh = new BoxMesh{Size = new Vector3(parameters.upperLegSize, parameters.upperLegSize, parameters.upperLegLength)};
			var upperLeg = characterBuilder.attachLimb(hip, new BodyPart
			{
				mesh = upperLegMesh,
				meshOffset = new Vector3(0, 0, parameters.upperLegLength/2),
				size = upperLegMesh.Size
			}, 
			new Transform3D(Basis.Identity, offset * parameters.hipWidth/2).RotatedLocal(Vector3.Right, Mathf.Pi/2));

			var lowerLegMesh = new BoxMesh{Size = new Vector3(parameters.lowerLegSize, parameters.lowerLegSize, parameters.lowerLegLength)};
			var lowerLeg = characterBuilder.attachLimb(upperLeg, new BodyPart
			{
				mesh = lowerLegMesh,
				meshOffset = new Vector3(0, 0, parameters.lowerLegLength/2),
				size = lowerLegMesh.Size
			}, 
			new Transform3D(Basis.Identity, Vector3.Back * parameters.upperLegLength));

			var feetMesh = new BoxMesh{Size = new Vector3(parameters.lowerLegSize, parameters.feetHeight, parameters.feetLength)};
			var feet = characterBuilder.attachLimb(lowerLeg, new BodyPart
			{
				mesh = feetMesh,
				meshOffset = new Vector3(0, 0, parameters.feetLength/2),
				size = feetMesh.Size
			},
			new Transform3D(Basis.Identity.Rotated(Vector3.Left, Mathf.DegToRad(90)), Vector3.Back * (parameters.lowerLegLength - parameters.feetHeight/2)));

			if (offset.X > 0)
			{
				characterBuilder.upperRightLegId = upperLeg;
				characterBuilder.lowerRightLegId = lowerLeg;
				characterBuilder.rightFeetId = feet;
			}
			else
			{
				characterBuilder.upperLeftLegId = upperLeg;
				characterBuilder.lowerLeftLegId = lowerLeg;
				characterBuilder.leftFeetId = feet;
			}
		}

		var torsoMesh = new BoxMesh{Size = new Vector3(parameters.torsoWidth, parameters.torsoLength, parameters.torsoDepth)};

		var torso = characterBuilder.attachLimb(hip, new BodyPart
		{
			mesh = torsoMesh,
			meshOffset = new Vector3(0, parameters.torsoLength/2, 0),
			size = torsoMesh.Size
		}, 
		new Transform3D(Basis.Identity, Vector3.Up * parameters.hipLength/2));

		characterBuilder.torsoId = torso;

		foreach (var offset in new List<Vector3>{Vector3.Left, Vector3.Right})
		{
			var upperArmMesh = new BoxMesh{Size = new Vector3(parameters.upperArmSize, parameters.upperArmSize, parameters.upperArmLength)};
			var upperArm = characterBuilder.attachLimb(torso, new BodyPart
			{
				mesh = upperArmMesh,
				meshOffset = new Vector3(0, 0, parameters.upperArmLength/2),
				size = upperArmMesh.Size
			}, 
			new Transform3D(Basis.Identity, Vector3.Up * parameters.torsoLength + offset * parameters.torsoWidth/2).RotatedLocal(Vector3.Up, Mathf.Sign(offset.X) * Mathf.Pi/2));

			var lowerArmMesh = new BoxMesh{Size = new Vector3(parameters.lowerArmSize, parameters.lowerArmSize, parameters.lowerArmLength)};
			var lowerArm = characterBuilder.attachLimb(upperArm, new BodyPart
			{
				mesh = lowerArmMesh,
				meshOffset = new Vector3(0, 0, parameters.lowerArmLength/2),
				size = lowerArmMesh.Size
			}, 
			new Transform3D(Basis.Identity, Vector3.Back * parameters.upperArmLength));

			if (offset.X > 0)
			{
				characterBuilder.upperRightArmId = upperArm;
				characterBuilder.lowerRightArmId = lowerArm;
			}
			else
			{
				characterBuilder.upperLeftArmId = upperArm;
				characterBuilder.lowerLeftArmId = lowerArm;
			}

			attachHand(new FpsViewModelParameters{
				handDepth=parameters.handDepth, 
				handLength=parameters.handLength, 
				handWidth=parameters.handWidth,
				lowerArmLength=parameters.lowerArmLength,
				upperArmLength=parameters.upperArmLength,
				lowerArmSize=parameters.lowerArmSize,
				upperArmSize=parameters.upperArmSize
				},
				characterBuilder, offset*Vector3.Left, lowerArm);
		}

		var neckMesh = new BoxMesh{Size = new Vector3(parameters.neckWidth, parameters.neckLength, parameters.neckDepth)};

		var neck = characterBuilder.attachLimb(torso, new BodyPart
		{
			mesh = neckMesh,
			meshOffset = new Vector3(0, parameters.neckLength/2, 0),
			size = neckMesh.Size
		}, 
		new Transform3D(Basis.Identity, Vector3.Up * parameters.torsoLength));
		characterBuilder.neckId = neck;

		var headMesh = new BoxMesh{Size = new Vector3(parameters.headWidth, parameters.headLength, parameters.headDepth)};

		var head = characterBuilder.attachLimb(neck, new BodyPart
		{
			mesh = headMesh,
			meshOffset = new Vector3(0, parameters.headLength/2, parameters.neckDepth),
			size = headMesh.Size
		}, 
		new Transform3D(Basis.Identity, Vector3.Up * parameters.neckLength));

		characterBuilder.headId = head;

		// foreach (var bodypart in characterBuilder.bodyPartInfos)
		// {
		// 	DebugDraw3D.DrawGizmo(bodypart.node.GlobalTransform, null, false, 1000);
		// }

		return characterBuilder;
		
	}
	

	public class FpsViewModelParameters
	{
		public float shoulderLength = 0.25f;
		public float upperArmLength = 0.25f;
		public float upperArmSize = 0.05f;
		public float lowerArmLength = 0.25f;
		public float lowerArmSize = 0.03f;

		public float handLength = 0.05f;
		public float handWidth = 0.06f;
		public float handDepth = 0.01f;

		public float upperFingerLength = 0.03f;
		public float lowerFingerLength = 0.03f;
		public float fingerSize = 0.01f;

	}

	public int rightHandId;
	public int leftHandId;
	public new List<int> rhFingersIds = [];
	public new List<int> lhFingersIds = [];

	public static CharacterBuilder buildFpsViewModel(Node3D parent, FpsViewModelParameters parameters)
	{
		var characterBuilder = new CharacterBuilder();
		
		var root = characterBuilder.createRoot(parent, new BodyPart
		{
			mesh = null
		});

		foreach (var offset in new List<Vector3>{Vector3.Left, Vector3.Right })
		{
			var upperArmMesh = new BoxMesh { Size = new Vector3(parameters.upperArmSize, parameters.upperArmSize, parameters.upperArmLength) };
			var upperArm = characterBuilder.attachLimb(root,

				new BodyPart
				{
					mesh = upperArmMesh,
					size = upperArmMesh.Size,
					meshOffset = Vector3.Back * parameters.upperArmLength / 2


				}, new Transform3D(Basis.Identity, offset * parameters.shoulderLength).RotatedLocal(Vector3.Up, Mathf.Sign(offset.X) * Mathf.Pi / 2));

			var lowerArmMesh = new BoxMesh { Size = new Vector3(parameters.lowerArmSize, parameters.lowerArmSize, parameters.lowerArmLength) };
			var lowerArm = characterBuilder.attachLimb(upperArm,

				new BodyPart
				{
					mesh = lowerArmMesh,
					size = lowerArmMesh.Size,
					meshOffset = Vector3.Back * parameters.lowerArmLength / 2


				}, new Transform3D(Basis.Identity, Vector3.Back * parameters.upperArmLength));


			if (offset.X > 0)
			{
				characterBuilder.upperRightArmId = upperArm;
				characterBuilder.lowerRightArmId = lowerArm;
			}
			else
			{
				characterBuilder.upperLeftArmId = upperArm;
				characterBuilder.lowerLeftArmId = lowerArm;
			}

			attachHand(parameters, characterBuilder, offset, lowerArm);
		}

		return characterBuilder;
	}

	private static void attachHand(FpsViewModelParameters parameters, CharacterBuilder characterBuilder, Vector3 offset, int lowerArm)
	{
		var handMesh = new BoxMesh { Size = new Vector3(parameters.handWidth, parameters.handDepth, parameters.handLength) };
		var hand = characterBuilder.attachLimb(lowerArm,
			new BodyPart
			{
				mesh = handMesh,
				size = handMesh.Size,
				meshOffset = Vector3.Back * parameters.handLength / 2

			}, new Transform3D(Basis.Identity, Vector3.Back * parameters.lowerArmLength));

		if (offset.X > 0)
		{
			characterBuilder.rightHandId = hand;
		}
		else
		{
			characterBuilder.leftHandId = hand;
		}

		var startingFingerOffset = new Vector3(Mathf.Sign(offset.X) * parameters.handWidth / 2, 0, parameters.handLength);
		var offsetBetweenFingers = 0.005f;
		foreach (var i in Enumerable.Range(0, 4))
		{
			var upperFingerOffset = startingFingerOffset + Mathf.Sign(offset.X) * Vector3.Left * i * (parameters.fingerSize + offsetBetweenFingers);
			var upperFingerMesh = new BoxMesh { Size = new Vector3(parameters.fingerSize, parameters.fingerSize, parameters.upperFingerLength) };
			var upperFinger = characterBuilder.attachLimb(hand, new BodyPart
			{
				mesh = upperFingerMesh,
				size = upperFingerMesh.Size,
				meshOffset = Vector3.Back * parameters.upperFingerLength / 2
			}, new Transform3D(Basis.Identity, upperFingerOffset));

			var lowerFingerMesh = new BoxMesh { Size = new Vector3(parameters.fingerSize, parameters.fingerSize, parameters.lowerFingerLength) };
			var lowerFinger = characterBuilder.attachLimb(upperFinger, new BodyPart
			{
				mesh = lowerFingerMesh,
				size = lowerFingerMesh.Size,
				meshOffset = Vector3.Back * parameters.lowerFingerLength / 2
			}, new Transform3D(Basis.Identity, Vector3.Back * parameters.upperFingerLength));

			if (offset.X > 0)
			{
				characterBuilder.rhFingersIds.Add(upperFinger);
				characterBuilder.rhFingersIds.Add(lowerFinger);
			}
			else
			{
				characterBuilder.lhFingersIds.Add(upperFinger);
				characterBuilder.lhFingersIds.Add(lowerFinger);
			}

		}

		var thumbOffset = new Vector3(Mathf.Sign(offset.X) * parameters.handWidth / 2, 0, parameters.handLength / 2);
		var thumbUpperMesh = new BoxMesh { Size = new Vector3(parameters.fingerSize, parameters.fingerSize, parameters.upperFingerLength) };
		var thumbUpper = characterBuilder.attachLimb(hand, new BodyPart
		{
			mesh = thumbUpperMesh,
			size = thumbUpperMesh.Size,
			meshOffset = Vector3.Back * parameters.upperFingerLength / 2
		}, new Transform3D(Basis.Identity, thumbOffset).RotatedLocal(Vector3.Up, Mathf.Sign(offset.X) * Mathf.Pi / 2));

		var thumbLowerMesh = new BoxMesh { Size = new Vector3(parameters.fingerSize, parameters.fingerSize, parameters.lowerFingerLength) };
		var thumbLower = characterBuilder.attachLimb(thumbUpper, new BodyPart
		{
			mesh = thumbLowerMesh,
			size = thumbLowerMesh.Size,
			meshOffset = Vector3.Back * parameters.lowerFingerLength / 2
		}, new Transform3D(Basis.Identity, Vector3.Back * parameters.upperFingerLength));

		if (offset.X > 0)
		{
			characterBuilder.rhFingersIds.Add(thumbUpper);
			characterBuilder.rhFingersIds.Add(thumbLower);
		}
		else
		{
			characterBuilder.lhFingersIds.Add(thumbUpper);
			characterBuilder.lhFingersIds.Add(thumbLower);
		}
	}

}

public static class TwoBoneIK
{
	public static (Transform3D First, Transform3D Second) solve(
		Transform3D firstBoneGlobalOriginal,
		Transform3D secondBoneLocalOriginal,
		float bone2Length,
		Vector3 targetGlobalPosition,
		Vector3 poleGlobalPosition)
		{
			var a = firstBoneGlobalOriginal.Origin;
			var b = (firstBoneGlobalOriginal * secondBoneLocalOriginal).Origin;

			var p = poleGlobalPosition;
			var t = targetGlobalPosition;

			var toT = t - a;

			var plane = new Plane(a, p, t);
			var z = (p - a).Normalized();
			var x = -plane.Normal;
			var y = z.Cross(x);

			// var bone1GlobalTransform = firstBoneGlobalOriginal.LookingAt(p, null, true);
			var bone1GlobalTransform = new Transform3D(new Basis(x, y, z), a);

			var (founSol, angle1, angle2) = ik2DTwoBone(false, a.DistanceTo(b), bone2Length, 
				new Vector2(toT.Dot(bone1GlobalTransform.Basis.Z), toT.Dot(bone1GlobalTransform.Basis.Y)) );

			bone1GlobalTransform = bone1GlobalTransform.RotatedLocal(Vector3.Right, -angle1);
			var bone2Local = secondBoneLocalOriginal.RotatedLocal(Vector3.Right, -angle2);

			return (bone1GlobalTransform, bone2Local);

		}

		///***************************************************************************************
		/// CalcIK_2D_TwoBoneAnalytic
		/// Given a two bone chain located at the origin (bone1 is the parent of bone2), this
		/// function will compute the bone angles needed for the end of the chain to line up
		/// with a target position. If there is no valid solution, the angles will be set to
		/// get as close to the target as possible.
		///  
		/// returns: True when a valid solution was found.
		///***************************************************************************************
		public static (bool, float, float) ik2DTwoBone
		(
			bool solvePosAngle2, // Solve for positive angle 2 instead of negative angle 2
			float length1,      // Length of bone 1. Assumed to be >= zero
			float length2,      // Length of bone 2. Assumed to be >= zero
			Vector2 target
		)
		{
			Debug.Assert(length1 >= 0);
			Debug.Assert(length2 >= 0);
			var angle2 = 0f;
		
			const float epsilon = 0.0001f; // used to prevent division by small numbers
		
			bool foundValidSolution = true;
		
			float targetDistSqr = (target.X*target.X + target.Y*target.Y);
		
			//===
			// Compute a new value for angle2 along with its cosine
			float sinAngle2;
			float cosAngle2;
		
			float cosAngle2_denom = 2*length1*length2;
			if( cosAngle2_denom > epsilon )
			{
				cosAngle2 =   (targetDistSqr - length1*length1 - length2*length2)
							/ (cosAngle2_denom);
		
				// if our result is not in the legal cosine range, we can not find a
				// legal solution for the target
				if( (cosAngle2 < -1.0) || (cosAngle2 > 1.0) )
					foundValidSolution = false;
		
				// clamp our value into range so we can calculate the best
				// solution when there are no valid ones
				cosAngle2 = Mathf.Max(-1, Mathf.Min( 1, cosAngle2 ) );
		
				// compute a new value for angle2
				angle2 = Mathf.Acos( cosAngle2 );
		
				// adjust for the desired bend direction
				if( !solvePosAngle2 )
					angle2 = -angle2;
		
				// compute the sine of our angle
				sinAngle2 = Mathf.Sin( angle2 );
			}
			else
			{
				// At least one of the bones had a zero length. This means our
				// solvable domain is a circle around the origin with a radius
				// equal to the sum of our bone lengths.
				float totalLenSqr = (length1 + length2) * (length1 + length2);
				if(    targetDistSqr < (totalLenSqr-epsilon)
					|| targetDistSqr > (totalLenSqr+epsilon) )
				{
					foundValidSolution = false;
				}
		
				// Only the value of angle1 matters at this point. We can just
				// set angle2 to zero. 
				angle2    = 0.0f;
				cosAngle2 = 1.0f;
				sinAngle2 = 0.0f;
			}
		
			//===
			// Compute the value of angle1 based on the sine and cosine of angle2
			float triAdjacent = length1 + length2*cosAngle2;
			float triOpposite = length2*sinAngle2;
		
			float tanY = target.Y*triAdjacent - target.X*triOpposite;
			float tanX = target.X*triAdjacent + target.Y*triOpposite;
		
			// Note that it is safe to call Atan2(0,0) which will happen if targetX and
			// targetY are zero
			var angle1 = Mathf.Atan2( tanY, tanX );
		
			return (foundValidSolution, angle1, angle2);
		}
}