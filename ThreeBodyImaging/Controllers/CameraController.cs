using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ThreeBodyImaging.DeviceAccess;

namespace ThreeBodyImaging.Controllers
{
    [ApiController]
    [Route("camera")]
    [AllowAnonymous]
    public class CameraController : ControllerBase
    {
        [HttpGet("frame")]
        public IActionResult Frame([FromQuery] double exposure = 0.1, [FromQuery] bool color = true)
        {
            TelescopeV1? telescope = TelescopeSession.Current;
            if (telescope?.AlpacaCamera?.Connected != true)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Camera is not connected.");
            }

            byte[]? jpegFrame = CameraPreviewHelper.TryCapturePreviewJpeg(telescope.AlpacaCamera, exposure, color);
            if (jpegFrame == null)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Unable to capture camera frame.");
            }

            Response.Headers.CacheControl = "no-store, no-cache";
            Response.Headers.Pragma = "no-cache";
            return File(jpegFrame, "image/jpeg");
        }

        [HttpGet("live")]
        public async Task<IActionResult> Live([FromQuery] double exposure = 0.1, [FromQuery] bool color = true)
        {
            TelescopeV1? telescope = TelescopeSession.Current;
            if (telescope?.AlpacaCamera?.Connected != true)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Camera is not connected.");
            }

            Response.Headers.CacheControl = "no-store, no-cache";
            Response.Headers.Pragma = "no-cache";
            Response.ContentType = "multipart/x-mixed-replace; boundary=frame";

            while (!HttpContext.RequestAborted.IsCancellationRequested)
            {
                byte[]? jpegFrame = CameraPreviewHelper.TryCapturePreviewJpeg(telescope.AlpacaCamera, exposure, color);
                if (jpegFrame == null)
                {
                    break;
                }

                await Response.WriteAsync("--frame\r\n");
                await Response.WriteAsync("Content-Type: image/jpeg\r\n");
                await Response.WriteAsync($"Content-Length: {jpegFrame.Length}\r\n\r\n");
                await Response.Body.WriteAsync(jpegFrame, HttpContext.RequestAborted);
                await Response.WriteAsync("\r\n");
                await Response.Body.FlushAsync(HttpContext.RequestAborted);
            }

            return new EmptyResult();
        }
    }
}
