using ASCOM.Alpaca.Clients;
using ASCOM.Common.DeviceInterfaces;
using OpenCvSharp;

namespace ThreeBodyImaging.DeviceAccess
{
    public static class CameraPreviewHelper
    {
        private static readonly object PreviewLock = new();

        public static byte[]? TryCapturePreviewJpeg(AlpacaCamera? camera, double exposureTime, bool isColorImage)
        {
            int[,]? image = CapturePreviewImageArray(camera, exposureTime);
            if (image == null)
            {
                return null;
            }

            using Mat previewImage = CreatePreviewImage(image, camera, isColorImage);
            return previewImage.ImEncode(".jpg");
        }

        private static int[,]? CapturePreviewImageArray(AlpacaCamera? camera, double exposureTime)
        {
            lock (PreviewLock)
            {
                if (camera == null || !camera.Connected)
                {
                    return null;
                }

                camera.Gain = 0;
                camera.StartExposure(exposureTime, false);

                while (!camera.ImageReady)
                {
                    Thread.Sleep(100);
                }

                return camera.ImageArray as int[,];
            }
        }

        private static Mat CreatePreviewImage(int[,] image, AlpacaCamera? camera, bool isColorImage)
        {
            Mat monochromeImage = CreatePreviewMonochromeImage(image);

            if (!isColorImage || camera == null || camera.SensorType == SensorType.Monochrome)
            {
                return monochromeImage;
            }

            Mat colorImage = new Mat();
            Cv2.CvtColor(monochromeImage, colorImage, GetPreviewBayerConversion(camera));
            monochromeImage.Dispose();
            return colorImage;
        }

        private static Mat CreatePreviewMonochromeImage(int[,] image)
        {
            int height = image.GetLength(0);
            int width = image.GetLength(1);
            int min = int.MaxValue;
            int max = int.MinValue;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int value = image[y, x];
                    if (value < min) min = value;
                    if (value > max) max = value;
                }
            }

            double range = max > min ? max - min : 1.0;
            Mat monochromeImage = new Mat(height, width, MatType.CV_8UC1);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int normalizedValue = (int)Math.Round((image[y, x] - min) * 255.0 / range);
                    normalizedValue = Math.Max(0, Math.Min(255, normalizedValue));
                    monochromeImage.Set(y, x, (byte)normalizedValue);
                }
            }

            return monochromeImage;
        }

        private static ColorConversionCodes GetPreviewBayerConversion(AlpacaCamera camera)
        {
            return (camera.BayerOffsetX, camera.BayerOffsetY) switch
            {
                (0, 0) => ColorConversionCodes.BayerRG2BGR,
                (1, 0) => ColorConversionCodes.BayerGR2BGR,
                (0, 1) => ColorConversionCodes.BayerGB2BGR,
                (1, 1) => ColorConversionCodes.BayerBG2BGR,
                _ => ColorConversionCodes.BayerRG2BGR
            };
        }
    }
}
