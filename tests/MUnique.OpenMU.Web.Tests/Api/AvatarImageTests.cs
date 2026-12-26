// <copyright file="AvatarImageTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.Tests.Api;

using System.IO;
using System.Threading;
using MUnique.OpenMU.Web.AdminPanel.Operations;
using MUnique.OpenMU.Web.AdminPanel.Operations.Avatars;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Png.Chunks;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.PixelFormats;

/// <summary>
/// Tests for the <see cref="AvatarImage"/>, which turns uploaded pictures into avatars.
/// </summary>
[TestFixture]
public class AvatarImageTests
{
    /// <summary>
    /// A PNG becomes a PNG of 128x128 pixels.
    /// </summary>
    [Test]
    public async Task PngBecomesSquarePngAsync()
    {
        var output = await AvatarImage.ProcessAsync(CreatePicture(300, 200, Color.Red, (image, stream) => image.SaveAsPng(stream)), null, CancellationToken.None).ConfigureAwait(false);

        AssertIsAvatar(output);
    }

    /// <summary>
    /// JPEG and WebP pictures are accepted, too.
    /// </summary>
    [Test]
    public async Task JpegAndWebpAreAcceptedAsync()
    {
        var jpeg = await AvatarImage.ProcessAsync(CreatePicture(64, 80, Color.Green, (image, stream) => image.SaveAsJpeg(stream)), null, CancellationToken.None).ConfigureAwait(false);
        var webp = await AvatarImage.ProcessAsync(CreatePicture(500, 500, Color.Blue, (image, stream) => image.SaveAsWebp(stream)), null, CancellationToken.None).ConfigureAwait(false);

        AssertIsAvatar(jpeg);
        AssertIsAvatar(webp);
    }

    /// <summary>
    /// Without a crop square, the square around the centre is taken; with one, exactly that square.
    /// </summary>
    [Test]
    public async Task CropTakesTheRequestedSquareAsync()
    {
        // Left third red, middle third green, right third blue.
        var data = CreatePicture(300, 100, Color.Red, (image, stream) =>
        {
            for (var x = 100; x < 300; x++)
            {
                for (var y = 0; y < 100; y++)
                {
                    image[x, y] = x < 200 ? Color.Lime.ToPixel<Rgba32>() : Color.Blue.ToPixel<Rgba32>();
                }
            }

            image.SaveAsPng(stream);
        });

        var centre = await AvatarImage.ProcessAsync(data, null, CancellationToken.None).ConfigureAwait(false);
        var right = await AvatarImage.ProcessAsync(data, new AvatarCrop(200, 0, 100), CancellationToken.None).ConfigureAwait(false);

        using var centreImage = Image.Load<Rgba32>(centre);
        using var rightImage = Image.Load<Rgba32>(right);
        Assert.That(centreImage[64, 64], Is.EqualTo(Color.Lime.ToPixel<Rgba32>()));
        Assert.That(rightImage[64, 64], Is.EqualTo(Color.Blue.ToPixel<Rgba32>()));
    }

    /// <summary>
    /// The crop square refers to the picture as it's shown: a photo stored sideways is turned upright first.
    /// </summary>
    [Test]
    public async Task CropRefersToTheUprightPictureAsync()
    {
        // Stored 200x100, shown 100x200 (EXIF orientation 6: turned by 90 degrees clockwise).
        var data = CreatePicture(200, 100, Color.Red, (image, stream) =>
        {
            image.Metadata.ExifProfile = new ExifProfile();
            image.Metadata.ExifProfile.SetValue(ExifTag.Orientation, (ushort)6);
            image.SaveAsJpeg(stream);
        });

        var lowerHalf = await AvatarImage.ProcessAsync(data, new AvatarCrop(0, 100, 100), CancellationToken.None).ConfigureAwait(false);

        AssertIsAvatar(lowerHalf);
        AssertRefused(data, new AvatarCrop(100, 0, 100));
    }

    /// <summary>
    /// A crop square which doesn't fit into the picture is refused.
    /// </summary>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="size">The size.</param>
    [TestCase(250, 0, 100)]
    [TestCase(0, 50, 100)]
    [TestCase(-1, 0, 50)]
    [TestCase(0, 0, 0)]
    public void CropOutsideOfThePictureIsRefused(int x, int y, int size)
    {
        var data = CreatePicture(300, 100, Color.Red, (image, stream) => image.SaveAsPng(stream));

        AssertRefused(data, new AvatarCrop(x, y, size));
    }

    /// <summary>
    /// Files which aren't pictures are refused, and so are pictures of other formats.
    /// </summary>
    [Test]
    public void NonPicturesAndOtherFormatsAreRefused()
    {
        AssertRefused("<?php echo 'not a picture'; ?>"u8.ToArray(), null);
        AssertRefused([], null);
        AssertRefused(CreatePicture(32, 32, Color.Red, (image, stream) => image.SaveAsGif(stream)), null);
        AssertRefused(CreatePicture(32, 32, Color.Red, (image, stream) => image.SaveAsBmp(stream)), null);

        // A PNG which is cut off.
        var png = CreatePicture(100, 100, Color.Red, (image, stream) => image.SaveAsPng(stream));
        AssertRefused(png.AsSpan(0, 40).ToArray(), null);
    }

    /// <summary>
    /// Files over 2 MiB and pictures over 4096 pixels wide or high are refused before they are decoded.
    /// </summary>
    [Test]
    public void OversizeIsRefused()
    {
        var tooLarge = new byte[AvatarImage.MaximumUploadBytes + 1];
        var png = CreatePicture(10, 10, Color.Red, (image, stream) => image.SaveAsPng(stream));
        png.CopyTo(tooLarge, 0);

        AssertRefused(tooLarge, null);
        AssertRefused(CreatePicture(4097, 8, Color.Red, (image, stream) => image.SaveAsPng(stream)), null);
    }

    /// <summary>
    /// The metadata of the uploaded picture is not part of the avatar.
    /// </summary>
    [Test]
    public async Task MetadataIsRemovedAsync()
    {
        var data = CreatePicture(50, 50, Color.Red, (image, stream) =>
        {
            var exif = new ExifProfile();
            exif.SetValue(ExifTag.Artist, "Secret Name");
            exif.SetValue(ExifTag.GPSLatitudeRef, "S");
            image.Metadata.ExifProfile = exif;
            image.Metadata.GetPngMetadata().TextData.Add(new PngTextData("Comment", "secret comment", string.Empty, string.Empty));
            image.SaveAsPng(stream);
        });

        var output = await AvatarImage.ProcessAsync(data, null, CancellationToken.None).ConfigureAwait(false);

        using var avatar = Image.Load(output);
        Assert.That(avatar.Metadata.ExifProfile, Is.Null);
        Assert.That(avatar.Metadata.GetPngMetadata().TextData, Is.Empty);
        Assert.That(System.Text.Encoding.Latin1.GetString(output), Does.Not.Contain("secret").And.Not.Contain("Secret"));
    }

    private static void AssertIsAvatar(byte[] output)
    {
        var info = Image.Identify(output);
        Assert.That(info.Metadata.DecodedImageFormat, Is.EqualTo(PngFormat.Instance));
        Assert.That((info.Width, info.Height), Is.EqualTo((AvatarImage.Size, AvatarImage.Size)));
    }

    private static void AssertRefused(byte[] data, AvatarCrop? crop)
    {
        var error = Assert.ThrowsAsync<AdminOperationException>(async () => await AvatarImage.ProcessAsync(data, crop, CancellationToken.None).ConfigureAwait(false));
        Assert.That(error!.Kind, Is.EqualTo(AdminOperationErrorKind.InvalidInput));
    }

    private static byte[] CreatePicture(int width, int height, Color color, Action<Image<Rgba32>, Stream> save)
    {
        using var image = new Image<Rgba32>(width, height, color.ToPixel<Rgba32>());
        using var stream = new MemoryStream();
        save(image, stream);
        return stream.ToArray();
    }
}
