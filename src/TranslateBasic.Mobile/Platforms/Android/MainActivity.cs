using Android.App;
using Android.Content;
using Android.Graphics;
using Android.Hardware.Display;
using Android.Media;
using Android.Media.Projection;
using Android.OS;
using Android.Util;
using Android.Views;
using Microsoft.Maui;
using Microsoft.Maui.Hosting;

namespace TranslateBasic.Mobile.Platforms.Android;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public sealed class MainActivity : MauiAppCompatActivity
{
    private const int ProjectionRequestCode = 4821;
    private static TaskCompletionSource<string?>? _captureCompletion;
    public static MainActivity Current { get; private set; } = null!;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        Current = this;
    }

    public Task<string?> CaptureScreenAsync()
    {
        if (_captureCompletion is not null)
            throw new InvalidOperationException("Đang có một yêu cầu chụp màn hình.");
        _captureCompletion = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var manager = (MediaProjectionManager?)GetSystemService(MediaProjectionService);
        if (manager is null)
        {
            _captureCompletion.TrySetException(new InvalidOperationException("Thiết bị không hỗ trợ MediaProjection."));
            return FinishCaptureTask();
        }
        StartActivityForResult(manager.CreateScreenCaptureIntent(), ProjectionRequestCode);
        return FinishCaptureTask();
    }

    private static async Task<string?> FinishCaptureTask()
    {
        var task = _captureCompletion!.Task;
        try { return await task; }
        finally { _captureCompletion = null; }
    }

    protected override async void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode != ProjectionRequestCode || _captureCompletion is null) return;
        if (resultCode != Result.Ok || data is null)
        {
            _captureCompletion.TrySetResult(null);
            return;
        }

        try
        {
            var manager = (MediaProjectionManager?)GetSystemService(MediaProjectionService)
                ?? throw new InvalidOperationException("MediaProjectionManager chưa sẵn sàng.");
            using var projection = manager.GetMediaProjection((int)resultCode, data);
            var imageData = await CaptureFrameAsync(projection);
            _captureCompletion.TrySetResult(imageData is null ? null : $"data:image/png;base64,{Convert.ToBase64String(imageData)}");
        }
        catch (Exception exception)
        {
            _captureCompletion.TrySetException(exception);
        }
    }

    private async Task<byte[]?> CaptureFrameAsync(MediaProjection projection)
    {
        var metrics = new DisplayMetrics();
#pragma warning disable CS0618
        WindowManager!.DefaultDisplay!.GetRealMetrics(metrics);
#pragma warning restore CS0618
        using var reader = ImageReader.NewInstance(metrics.WidthPixels, metrics.HeightPixels, ImageFormatType.Rgba8888, 2);
        using var callback = new ProjectionCallback();
        projection.RegisterCallback(callback, null);
        using var display = projection.CreateVirtualDisplay("TranslateBasicCapture", metrics.WidthPixels, metrics.HeightPixels, (int)metrics.Density, VirtualDisplayFlags.AutoMirror, reader.Surface, null, null);
        try
        {
            // Allow SurfaceFlinger to deliver a frame only after Android's system consent dialog succeeded.
            for (var attempt = 0; attempt < 20; attempt++)
            {
                await Task.Delay(100);
                using var image = reader.AcquireLatestImage();
                if (image is null) continue;
                var plane = image.GetPlanes()![0];
                var pixelStride = plane.PixelStride;
                var rowStride = plane.RowStride;
                var paddedWidth = rowStride / pixelStride;
                using var padded = Bitmap.CreateBitmap(paddedWidth, metrics.HeightPixels, Bitmap.Config.Argb8888!);
                using (var pixels = plane.Buffer)
                    padded.CopyPixelsFromBuffer(pixels);
                using var cropped = Bitmap.CreateBitmap(padded, 0, 0, metrics.WidthPixels, metrics.HeightPixels);
                using var output = new MemoryStream();
                cropped.Compress(Bitmap.CompressFormat.Png!, 100, output);
                return output.ToArray();
            }
            throw new InvalidOperationException("Không nhận được khung hình màn hình. Hãy thử lại.");
        }
        finally
        {
            projection.UnregisterCallback(callback);
            projection.Stop();
        }
    }

    private sealed class ProjectionCallback : MediaProjection.Callback
    {
        public override void OnStop() { }
    }
}
