using OpenCvSharp;

namespace ThreeBodyImaging.Helpers
{
    public static class ImageProcessingHelper
    {
        public static void StoreResizeThumbnail(string imagePath, string thumbnailPath, int width, int height)
        {
            Mat image = Cv2.ImRead(imagePath);
            Mat thumbnail = new Mat();
            Cv2.Resize(image, thumbnail, new OpenCvSharp.Size(width, height));
            Cv2.ImWrite(thumbnailPath, thumbnail);
        }
    }
}