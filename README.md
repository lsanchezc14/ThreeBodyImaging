# ThreeBodyImaging

<img src="ThreeBodyImaging/wwwroot/images/Logo.jpeg" alt="Logo" width="1000" />

## Overview
ThreeBodyImaging is a Blazor-based application for connecting to Alpaca-compatible telescopes and cameras on your local network. It allows you to control the telescope, connect to its camera, and capture astronomical images easily.

Disclaimer: This software is a work in progress and mostly used for fun. Please enjoy :). 

## How to Use

1. **Connect to the Alpaca Device**
   - Ensure your Alpaca-compatible telescope is powered on and connected to the same network as your computer.
   - Open the app and navigate to the device connection page.
   - Enter the IP address and port of your Alpaca device.
   - ![Step 1](Images/home.png)

2. **Select and Connect to the Camera**
   - After connecting to the telescope, select the camera device from the list.
   - ![Step 2](Images/telescope_1.png)
   - ![Step 3](Images/telescope_2.png)

3. **Take Pictures**
   - Use the interface to capture images from the telescope's camera.
   - ![Step 4](Images/telescope_3.png)
   - ![Step 5](Images/telescope_4.png)

## Example Output
Captured images will appear similar to the following examples:

- ![Example 1](ThreeBodyImaging/Photos/photo.png)
- ![Example 2](ThreeBodyImaging/Photos/photo_rgb.png)
- ![Example 3](ThreeBodyImaging/Photos/photo_rggb.png)
- ![Example 4](ThreeBodyImaging/Photos/photo_grbg.png)
- ![Example 5](ThreeBodyImaging/Photos/photo_gbrg.png)
- ![Example 6](ThreeBodyImaging/Photos/photo_bggr.png)

## Notes
- Make sure your firewall allows communication with the Alpaca device.
- For best results, use the latest version of your browser.
