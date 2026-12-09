using System;
using System.Collections.Generic;

namespace MeshCo3D;

internal static class Rig
{
    private const int MaxInfluences = 4;
    private const int MaxSurfaceBoneDistance = 2;

    public static List<RigBone> Humanoid(float height, float widthX, bool mixamoNames)
    {
        if (height < 0.0001f)
        {
            height = 1f;
        }
        float num = height;
        string text = (mixamoNames ? "mixamorig:" : "");
        List<RigBone> list = new List<RigBone>();
        int parent = Add(list, text + "Hips", -1, 0f, 0.55f * num);
        int parent2 = Add(list, text + "Spine", parent, 0f, 0.62f * num);
        int parent3 = Add(list, text + "Spine1", parent2, 0f, 0.7f * num);
        int num2 = Add(list, text + "Spine2", parent3, 0f, 0.78f * num);
        int parent4 = Add(list, text + "Neck", num2, 0f, 0.86f * num);
        int parent5 = Add(list, text + "Head", parent4, 0f, 0.9f * num);
        Add(list, text + "HeadTop_End", parent5, 0f, 1f * num);
        float shoulderX = 0.055f * num;
        float armX = 0.16f * num;
        float elbowX = 0.36f * num;
        float handX = 0.55f * num;
        Side(list, text, "Left", 1f, num2, shoulderX, armX, elbowX, handX, num);
        Side(list, text, "Right", -1f, num2, shoulderX, armX, elbowX, handX, num);
        return list;
    }

    private static void Side(List<RigBone> b, string p, string side, float dir, int spine2, float shoulderX, float armX, float elbowX, float handX, float h)
    {
        int parent = Add(b, p + side + "Shoulder", spine2, dir * shoulderX, 0.85f * h);
        int parent2 = Add(b, p + side + "Arm", parent, dir * armX, 0.85f * h);
        int parent3 = Add(b, p + side + "ForeArm", parent2, dir * elbowX, 0.85f * h);
        Add(b, p + side + "Hand", parent3, dir * handX, 0.85f * h);
        int parent4 = Add(b, p + side + "UpLeg", 0, dir * 0.09f * h, 0.52f * h);
        int parent5 = Add(b, p + side + "Leg", parent4, dir * 0.09f * h, 0.28f * h);
        int parent6 = Add(b, p + side + "Foot", parent5, dir * 0.09f * h, 0.05f * h);
        Add(b, p + side + "ToeBase", parent6, dir * 0.09f * h, 0.02f * h);
    }

    private static int Add(List<RigBone> list, string name, int parent, float x, float y)
    {
        RigBone rigBone = new RigBone();
        rigBone.Name = name;
        rigBone.Parent = parent;
        rigBone.X = x;
        rigBone.Y = y;
        rigBone.Z = 0f;
        list.Add(rigBone);
        return list.Count - 1;
    }

    // Assigns four normalized influences per vertex. The initial estimate is
    // geometric; a topology-aware surface pass then refines it over mesh edges.
    public static List<int>[] Skinning(G3 mesh, List<RigBone> bones, out List<float>[] weights)
    {
        int vertexCount = (mesh == null || mesh.P == null) ? 0 : mesh.P.Count / 3;
        int boneCount = (bones == null) ? 0 : bones.Count;
        List<int>[] verticesByBone = new List<int>[boneCount];
        weights = new List<float>[boneCount];

        for (int b = 0; b < boneCount; b++)
        {
            verticesByBone[b] = new List<int>();
            weights[b] = new List<float>();
        }

        if (vertexCount == 0 || boneCount == 0)
        {
            return verticesByBone;
        }

        mesh.Bounds(out var min, out var max);
        float modelScale = Math.Max(max[0] - min[0], Math.Max(max[1] - min[1], max[2] - min[2]));
        modelScale = Math.Max(modelScale, 0.0001f);

        int[] vertexBones = new int[vertexCount * MaxInfluences];
        float[] vertexWeights = new float[vertexCount * MaxInfluences];
        int[] bestBones = new int[MaxInfluences];
        float[] bestDistances = new float[MaxInfluences];

        for (int vertex = 0; vertex < vertexCount; vertex++)
        {
            int vertexOffset = vertex * 3;
            float px = mesh.P[vertexOffset];
            float py = mesh.P[vertexOffset + 1];
            float pz = mesh.P[vertexOffset + 2];

            for (int slot = 0; slot < MaxInfluences; slot++)
            {
                bestBones[slot] = -1;
                bestDistances[slot] = float.MaxValue;
            }

            for (int boneIndex = 0; boneIndex < boneCount; boneIndex++)
            {
                RigBone bone = bones[boneIndex];
                float ax = bone.X;
                float ay = bone.Y;
                float az = bone.Z;
                float bx = ax;
                float by = ay + modelScale * 0.04f;
                float bz = az;

                int parentIndex = bone.Parent;
                if (parentIndex >= 0 && parentIndex < boneCount && parentIndex != boneIndex)
                {
                    RigBone parent = bones[parentIndex];
                    bx = parent.X;
                    by = parent.Y;
                    bz = parent.Z;
                }

                float distance = DistToSegment(px, py, pz, ax, ay, az, bx, by, bz);
                InsertNearest(bestBones, bestDistances, boneIndex, distance);
            }

            float nearest = bestDistances[0];
            float maxDistance = nearest + Math.Max(modelScale * 0.045f, nearest * 1.85f);
            float total = 0f;

            for (int slot = 0; slot < MaxInfluences; slot++)
            {
                int boneIndex = bestBones[slot];
                if (boneIndex < 0 || bestDistances[slot] > maxDistance)
                {
                    continue;
                }

                RigBone bone = bones[boneIndex];
                float bx = bone.X;
                float by = bone.Y;
                float bz = bone.Z;
                int parentIndex = bone.Parent;
                if (parentIndex >= 0 && parentIndex < boneCount && parentIndex != boneIndex)
                {
                    RigBone parent = bones[parentIndex];
                    float dx = bx - parent.X;
                    float dy = by - parent.Y;
                    float dz = bz - parent.Z;
                    float segmentLength = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                    float softness = Math.Max(modelScale * 0.0025f, segmentLength * 0.035f);
                    float d = bestDistances[slot];
                    float value = 1f / (d * d + softness * softness);
                    vertexBones[vertex * MaxInfluences + slot] = boneIndex;
                    vertexWeights[vertex * MaxInfluences + slot] = value;
                    total += value;
                }
                else
                {
                    float softness = modelScale * 0.004f;
                    float d = bestDistances[slot];
                    float value = 1f / (d * d + softness * softness);
                    vertexBones[vertex * MaxInfluences + slot] = boneIndex;
                    vertexWeights[vertex * MaxInfluences + slot] = value;
                    total += value;
                }
            }

            if (total <= 1e-20f)
            {
                vertexBones[vertex * MaxInfluences] = 0;
                vertexWeights[vertex * MaxInfluences] = 1f;
                continue;
            }

            int offset = vertex * MaxInfluences;
            for (int slot = 0; slot < MaxInfluences; slot++)
            {
                vertexWeights[offset + slot] /= total;
            }
        }

        RefineBySurfaceTopology(mesh, bones, vertexBones, vertexWeights);

        for (int vertex = 0; vertex < vertexCount; vertex++)
        {
            int offset = vertex * MaxInfluences;
            for (int slot = 0; slot < MaxInfluences; slot++)
            {
                int boneIndex = vertexBones[offset + slot];
                float weight = vertexWeights[offset + slot];
                if (boneIndex >= 0 && boneIndex < boneCount && weight > 0f)
                {
                    verticesByBone[boneIndex].Add(vertex);
                    weights[boneIndex].Add(weight);
                }
            }
        }

        return verticesByBone;
    }

    private static void InsertNearest(int[] bestBones, float[] bestDistances, int boneIndex, float distance)
    {
        for (int slot = 0; slot < MaxInfluences; slot++)
        {
            if (distance < bestDistances[slot])
            {
                for (int move = MaxInfluences - 1; move > slot; move--)
                {
                    bestDistances[move] = bestDistances[move - 1];
                    bestBones[move] = bestBones[move - 1];
                }
                bestDistances[slot] = distance;
                bestBones[slot] = boneIndex;
                return;
            }
        }
    }

    // Builds one-ring vertex adjacency from triangle edges. Edge lengths and
    // vertex-normal agreement prevent smoothing across long or sharp seams.
    private static bool BuildSurfaceAdjacency(G3 mesh, int vertexCount, out List<int>[] neighbors, out List<float>[] edgeFactors)
    {
        neighbors = null;
        edgeFactors = null;
        if (mesh.I == null || mesh.I.Count < 3)
        {
            return false;
        }

        long[] edgeKeys = new long[mesh.I.Count];
        int edgeCount = 0;
        for (int i = 0; i + 2 < mesh.I.Count; i += 3)
        {
            int a = mesh.I[i];
            int b = mesh.I[i + 1];
            int c = mesh.I[i + 2];
            AddEdgeKey(edgeKeys, ref edgeCount, a, b, vertexCount);
            AddEdgeKey(edgeKeys, ref edgeCount, b, c, vertexCount);
            AddEdgeKey(edgeKeys, ref edgeCount, c, a, vertexCount);
        }

        if (edgeCount == 0)
        {
            return false;
        }

        Array.Sort(edgeKeys, 0, edgeCount);
        double lengthSum = 0.0;
        int uniqueCount = 0;
        long previous = -1L;

        for (int i = 0; i < edgeCount; i++)
        {
            long key = edgeKeys[i];
            if (key == previous)
            {
                continue;
            }
            previous = key;
            int a = (int)(key >> 32);
            int b = (int)(key & 0xffffffffL);
            float length = EdgeLength(mesh, a, b);
            if (length > 1e-12f && IsFinite(length))
            {
                lengthSum += length;
                uniqueCount++;
            }
        }

        if (uniqueCount == 0)
        {
            return false;
        }

        float averageLength = (float)(lengthSum / uniqueCount);
        if (averageLength <= 1e-12f || !IsFinite(averageLength))
        {
            return false;
        }

        neighbors = new List<int>[vertexCount];
        edgeFactors = new List<float>[vertexCount];
        previous = -1L;

        for (int i = 0; i < edgeCount; i++)
        {
            long key = edgeKeys[i];
            if (key == previous)
            {
                continue;
            }
            previous = key;

            int a = (int)(key >> 32);
            int b = (int)(key & 0xffffffffL);
            float length = EdgeLength(mesh, a, b);
            if (length <= 1e-12f || !IsFinite(length))
            {
                continue;
            }

            float ratio = length / averageLength;
            float lengthFactor = 1f / (1f + ratio * ratio * 0.35f);
            float normalFactor = NormalAffinity(mesh, a, b);
            float factor = lengthFactor * normalFactor;
            if (factor <= 1e-5f)
            {
                continue;
            }

            if (neighbors[a] == null)
            {
                neighbors[a] = new List<int>(6);
                edgeFactors[a] = new List<float>(6);
            }
            if (neighbors[b] == null)
            {
                neighbors[b] = new List<int>(6);
                edgeFactors[b] = new List<float>(6);
            }

            neighbors[a].Add(b);
            edgeFactors[a].Add(factor);
            neighbors[b].Add(a);
            edgeFactors[b].Add(factor);
        }

        return true;
    }

    private static void AddEdgeKey(long[] keys, ref int count, int a, int b, int vertexCount)
    {
        if (a < 0 || b < 0 || a >= vertexCount || b >= vertexCount || a == b)
        {
            return;
        }
        if (a > b)
        {
            int swap = a;
            a = b;
            b = swap;
        }
        keys[count++] = ((long)a << 32) | (uint)b;
    }

    private static float EdgeLength(G3 mesh, int a, int b)
    {
        int ia = a * 3;
        int ib = b * 3;
        float dx = mesh.P[ia] - mesh.P[ib];
        float dy = mesh.P[ia + 1] - mesh.P[ib + 1];
        float dz = mesh.P[ia + 2] - mesh.P[ib + 2];
        return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
    }

    private static float NormalAffinity(G3 mesh, int a, int b)
    {
        if (!mesh.HasNormals)
        {
            return 1f;
        }

        int ia = a * 3;
        int ib = b * 3;
        float ax = mesh.N[ia];
        float ay = mesh.N[ia + 1];
        float az = mesh.N[ia + 2];
        float bx = mesh.N[ib];
        float by = mesh.N[ib + 1];
        float bz = mesh.N[ib + 2];

        float al = (float)Math.Sqrt(ax * ax + ay * ay + az * az);
        float bl = (float)Math.Sqrt(bx * bx + by * by + bz * bz);
        if (al <= 1e-8f || bl <= 1e-8f)
        {
            return 1f;
        }

        float dot = (ax * bx + ay * by + az * bz) / (al * bl);
        dot = Math.Max(0f, Math.Min(1f, dot));
        return 0.15f + 0.85f * dot * dot;
    }

    // Segment relationships are represented as a small graph. This is the
    // deterministic counterpart of the joint-graph distance used by Puppeteer.
    private static int[,] BuildBoneGraphDistances(List<RigBone> bones)
    {
        int count = bones.Count;
        List<int>[] graph = new List<int>[count];
        for (int i = 0; i < count; i++)
        {
            graph[i] = new List<int>(4);
        }

        for (int i = 0; i < count; i++)
        {
            int parent = bones[i].Parent;
            if (parent >= 0 && parent < count && parent != i)
            {
                graph[i].Add(parent);
                graph[parent].Add(i);
            }
        }

        // Sibling segments meet at a common parent joint.
        for (int i = 0; i < count; i++)
        {
            int parentI = bones[i].Parent;
            if (parentI < 0 || parentI >= count)
            {
                continue;
            }
            for (int j = i + 1; j < count; j++)
            {
                if (bones[j].Parent == parentI)
                {
                    graph[i].Add(j);
                    graph[j].Add(i);
                }
            }
        }

        int[,] distances = new int[count, count];
        Queue<int> queue = new Queue<int>();
        for (int start = 0; start < count; start++)
        {
            for (int j = 0; j < count; j++)
            {
                distances[start, j] = -1;
            }

            queue.Clear();
            distances[start, start] = 0;
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                for (int n = 0; n < graph[current].Count; n++)
                {
                    int next = graph[current][n];
                    if (distances[start, next] >= 0)
                    {
                        continue;
                    }
                    distances[start, next] = distances[start, current] + 1;
                    queue.Enqueue(next);
                }
            }
        }
        return distances;
    }

    private static void RefineBySurfaceTopology(G3 mesh, List<RigBone> bones, int[] vertexBones, float[] vertexWeights)
    {
        int vertexCount = mesh.P.Count / 3;
        int boneCount = bones.Count;
        if (vertexCount < 4 || boneCount < 2)
        {
            return;
        }

        if (!BuildSurfaceAdjacency(mesh, vertexCount, out var neighbors, out var edgeFactors))
        {
            return;
        }

        int[,] boneGraphDistances = BuildBoneGraphDistances(bones);
        int[] nextBones = new int[vertexBones.Length];
        float[] nextWeights = new float[vertexWeights.Length];
        float[] accumulator = new float[boneCount];
        List<int> touched = new List<int>(Math.Min(boneCount, 24));
        int[] topBones = new int[MaxInfluences];
        float[] topWeights = new float[MaxInfluences];

        for (int vertex = 0; vertex < vertexCount; vertex++)
        {
            int offset = vertex * MaxInfluences;
            touched.Clear();

            // Keep the local geometric estimate dominant.
            for (int slot = 0; slot < MaxInfluences; slot++)
            {
                int bone = vertexBones[offset + slot];
                float value = vertexWeights[offset + slot];
                if (bone >= 0 && value > 0f)
                {
                    Accumulate(accumulator, touched, bone, value * 0.72f);
                }
            }

            List<int> localNeighbors = neighbors[vertex];
            List<float> localFactors = edgeFactors[vertex];
            if (localNeighbors != null && localNeighbors.Count > 0)
            {
                float factorSum = 0f;
                for (int n = 0; n < localFactors.Count; n++)
                {
                    factorSum += localFactors[n];
                }

                int dominantBone = vertexBones[offset];
                if (factorSum > 1e-8f && dominantBone >= 0)
                {
                    for (int n = 0; n < localNeighbors.Count; n++)
                    {
                        int neighbor = localNeighbors[n];
                        float neighborBlend = 0.28f * localFactors[n] / factorSum;
                        int neighborOffset = neighbor * MaxInfluences;

                        for (int slot = 0; slot < MaxInfluences; slot++)
                        {
                            int bone = vertexBones[neighborOffset + slot];
                            float value = vertexWeights[neighborOffset + slot];
                            if (bone < 0 || value <= 0f)
                            {
                                continue;
                            }

                            int graphDistance = boneGraphDistances[dominantBone, bone];
                            if (graphDistance < 0 || graphDistance > MaxSurfaceBoneDistance)
                            {
                                continue;
                            }

                            float graphFactor = 1f / (1f + graphDistance * 0.45f);
                            Accumulate(accumulator, touched, bone, value * neighborBlend * graphFactor);
                        }
                    }
                }
            }

            SelectAndNormalize(accumulator, touched, topBones, topWeights);
            for (int slot = 0; slot < MaxInfluences; slot++)
            {
                nextBones[offset + slot] = topBones[slot];
                nextWeights[offset + slot] = topWeights[slot];
            }

            for (int i = 0; i < touched.Count; i++)
            {
                accumulator[touched[i]] = 0f;
            }
        }

        Array.Copy(nextBones, vertexBones, nextBones.Length);
        Array.Copy(nextWeights, vertexWeights, nextWeights.Length);
    }

    private static void Accumulate(float[] accumulator, List<int> touched, int bone, float value)
    {
        if (bone < 0 || bone >= accumulator.Length || value <= 0f || !IsFinite(value))
        {
            return;
        }
        if (accumulator[bone] <= 0f)
        {
            touched.Add(bone);
        }
        accumulator[bone] += value;
    }

    private static void SelectAndNormalize(float[] accumulator, List<int> touched, int[] topBones, float[] topWeights)
    {
        for (int slot = 0; slot < MaxInfluences; slot++)
        {
            topBones[slot] = -1;
            topWeights[slot] = 0f;
        }

        for (int i = 0; i < touched.Count; i++)
        {
            int bone = touched[i];
            float value = accumulator[bone];
            for (int slot = 0; slot < MaxInfluences; slot++)
            {
                if (value > topWeights[slot])
                {
                    for (int move = MaxInfluences - 1; move > slot; move--)
                    {
                        topWeights[move] = topWeights[move - 1];
                        topBones[move] = topBones[move - 1];
                    }
                    topWeights[slot] = value;
                    topBones[slot] = bone;
                    break;
                }
            }
        }

        float max = topWeights[0];
        float threshold = max * 0.0125f;
        float total = 0f;
        for (int slot = 0; slot < MaxInfluences; slot++)
        {
            if (topWeights[slot] < threshold)
            {
                topWeights[slot] = 0f;
                topBones[slot] = -1;
            }
            total += topWeights[slot];
        }

        if (total <= 1e-20f)
        {
            return;
        }

        for (int slot = 0; slot < MaxInfluences; slot++)
        {
            topWeights[slot] /= total;
        }
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private static float DistToSegment(float px, float py, float pz, float ax, float ay, float az, float bx, float by, float bz)
    {
        float num = bx - ax;
        float num2 = by - ay;
        float num3 = bz - az;
        float num4 = px - ax;
        float num5 = py - ay;
        float num6 = pz - az;
        float num7 = num * num + num2 * num2 + num3 * num3;
        float num8 = ((num7 <= 1E-09f) ? 0f : ((num4 * num + num5 * num2 + num6 * num3) / num7));
        if (num8 < 0f)
        {
            num8 = 0f;
        }
        else if (num8 > 1f)
        {
            num8 = 1f;
        }
        float num9 = num4 - num * num8;
        float num10 = num5 - num2 * num8;
        float num11 = num6 - num3 * num8;
        return (float)Math.Sqrt(num9 * num9 + num10 * num10 + num11 * num11);
    }
}
