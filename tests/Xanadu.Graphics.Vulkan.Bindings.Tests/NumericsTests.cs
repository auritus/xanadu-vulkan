// --------------------------------------------------------------------------------
// Xanadu.NET
//
// MIT License (see LICENSE file for details)
// --------------------------------------------------------------------------------

using System.Numerics;

namespace Xanadu.Graphics.Vulkan.Bindings.Tests;

public class NumericsTests
{
    [Fact]
    public void TransformMatrix_FromMatrix4x4_TransformsPointsLikeSystemNumerics()
    {
        Matrix4x4 matrix = Matrix4x4.CreateScale(2, 3, 4)
            * Matrix4x4.CreateRotationZ(MathF.PI / 2)
            * Matrix4x4.CreateTranslation(1, 2, 3);
        var point = new Vector3(5, 6, 7);

        var transform = new TransformMatrixKhr(matrix);

        AssertEqual(Vector3.Transform(point, matrix), Apply(transform, point));
    }

    [Fact]
    public void TransformMatrix_FromTranslation_StoresTranslationInLastColumn()
    {
        var transform = new TransformMatrixKhr(Matrix4x4.CreateTranslation(1, 2, 3));

        Assert.Equal(1f, transform.Matrix[0, 3]);
        Assert.Equal(2f, transform.Matrix[1, 3]);
        Assert.Equal(3f, transform.Matrix[2, 3]);
        Assert.Equal(1f, transform.Matrix[0, 0]);
        Assert.Equal(0f, transform.Matrix[0, 1]);
    }

    [Fact]
    public void TransformMatrix_ToMatrix4x4_RoundTripsAffineMatrix()
    {
        Matrix4x4 matrix = Matrix4x4.CreateFromYawPitchRoll(0.1f, 0.2f, 0.3f) * Matrix4x4.CreateTranslation(4, 5, 6);

        Assert.Equal(matrix, new TransformMatrixKhr(matrix).ToMatrix4x4());
    }

    [Fact]
    public void BlendConstantsVector_MapsElementsInOrder()
    {
        var info = new PipelineColorBlendStateCreateInfo
        {
            BlendConstantsVector = new Vector4(1, 2, 3, 4),
        };

        Assert.Equal([1f, 2f, 3f, 4f], ((ReadOnlySpan<float>)info.BlendConstants).ToArray());

        info.BlendConstants[2] = 9;

        Assert.Equal(new Vector4(1, 2, 9, 4), info.BlendConstantsVector);
    }

    [Fact]
    public void ColorVector_MapsElementsInOrder()
    {
        var label = new DebugUtilsLabelExt
        {
            ColorVector = new Vector4(0.1f, 0.2f, 0.3f, 0.4f),
        };
        var marker = new DebugMarkerMarkerInfoExt
        {
            ColorVector = new Vector4(0.5f, 0.6f, 0.7f, 0.8f),
        };

        Assert.Equal(0.3f, label.Color[2]);
        Assert.Equal(0.8f, marker.Color[3]);
        Assert.Equal(new Vector4(0.1f, 0.2f, 0.3f, 0.4f), label.ColorVector);
    }

    [Fact]
    public void ClearColorValue_FromVector4_SetsFloat32()
    {
        var value = new ClearColorValue(new Vector4(1, 0.5f, 0.25f, 0));

        Assert.Equal(1f, value.Float32[0]);
        Assert.Equal(0.25f, value.Float32[2]);
        Assert.Equal(new Vector4(1, 0.5f, 0.25f, 0), value.Float32Vector);
    }

    [Fact]
    public void AabbPositions_FromCorners_SetsFields()
    {
        var box = new AabbPositionsKhr(new Vector3(1, 2, 3), new Vector3(4, 5, 6));

        Assert.Equal(2f, box.MinY);
        Assert.Equal(6f, box.MaxZ);
        Assert.Equal(new Vector3(1, 2, 3), box.Min);
        Assert.Equal(new Vector3(4, 5, 6), box.Max);
    }

    [Fact]
    public void PartitionTranslationVector_MapsElementsInOrder()
    {
        var data = new PartitionedAccelerationStructureWritePartitionTranslationDataNv
        {
            PartitionTranslationVector = new Vector3(1, 2, 3),
        };

        Assert.Equal(3f, data.PartitionTranslation[2]);
        Assert.Equal(new Vector3(1, 2, 3), data.PartitionTranslationVector);
    }

    [Fact]
    public void Vector2Structs_RoundTrip()
    {
        var value = new Vector2(0.25f, 0.75f);

        Assert.Equal(0.75f, new XYColorExt(value).Y);
        Assert.Equal(0.75f, new SampleLocationExt(value).Y);
        Assert.Equal(0.75f, new ViewportWScalingNv(value).Ycoeff);
        Assert.Equal(value, new XYColorExt(value).ToVector2());
        Assert.Equal(value, new SampleLocationExt(value).ToVector2());
        Assert.Equal(value, new ViewportWScalingNv(value).ToVector2());
    }

    [Fact]
    public void SrtData_RotationAndTranslation_MapToFields()
    {
        var data = new SRTDataNv
        {
            Rotation = new Quaternion(1, 2, 3, 4),
            Translation = new Vector3(5, 6, 7),
        };

        Assert.Equal(3f, data.Qz);
        Assert.Equal(4f, data.Qw);
        Assert.Equal(6f, data.Ty);
        Assert.Equal(new Quaternion(1, 2, 3, 4), data.Rotation);
        Assert.Equal(new Vector3(5, 6, 7), data.Translation);
    }

    #region Implementation

    // Applies the matrix as Vulkan does: to a column vector, translation in the fourth column.
    private static Vector3 Apply(TransformMatrixKhr transform, Vector3 point)
    {
        Span<float> input = [point.X, point.Y, point.Z, 1];
        Span<float> output = stackalloc float[3];
        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 4; column++)
            {
                output[row] += transform.Matrix[row, column] * input[column];
            }
        }

        return new Vector3(output[0], output[1], output[2]);
    }

    private static void AssertEqual(Vector3 expected, Vector3 actual)
    {
        Assert.True(Vector3.Distance(expected, actual) < 1e-4f, $"Expected {expected}, got {actual}.");
    }

    #endregion
}
