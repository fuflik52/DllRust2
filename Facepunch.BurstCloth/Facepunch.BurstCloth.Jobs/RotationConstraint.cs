using System;
using Unity.Mathematics;

namespace Facepunch.BurstCloth.Jobs;

[Serializable]
internal struct RotationConstraint(bool3 constraints, float2 x, float2 y, float2 z)
{
	public bool3 Constraints = constraints;

	public float2 X = x;

	public float2 Y = y;

	public float2 Z = z;
}
