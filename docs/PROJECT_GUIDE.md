# HKTM Vision Machine - Project Guide

Tai lieu nay ghi lai cach project dang duoc xay dung: kien truc, DI, config,
DLL vendor, luong chay, va cach debug. Muc tieu la de sau nay mo lai van hieu
code di tu dau den dau.

## 1. Muc Tieu Phan Mem

Phan mem nay la ung dung WinForms dung cho may cong nghiep:

- Ket noi PLC Mitsubishi bang MC Protocol.
- Ket noi camera HIK bang MVS SDK.
- Grab anh tu camera.
- Dua anh vao Cognex VisionPro `.vpp`.
- Nhan ket qua OK/NG.
- Hien thi UI gom Home, PLC, Vision, Robot, Model.
- Sau nay ghi ket qua ve PLC va dieu khien robot.

Luong may that du kien:

```text
PLC trigger
-> PC app nhan trigger
-> Camera HIK chup anh
-> VisionPro xu ly anh
-> Ket qua OK/NG
-> PC app ghi ket qua ve PLC
-> Robot/PLC xu ly tiep
```

## 2. Kien Truc Project

Solution hien co cac project:

```text
HVisionMachine.Domain
HVisionMachine.Application
HVisionMachine.Infrastructure
VisionMachine.UI
```

Y nghia tung tang:

```text
Domain
= dinh nghia model, enum, interface cot loi.
= khong phu thuoc WinForms, PLC SDK, Camera SDK, Cognex.

Application
= nghiep vu ung dung.
= MainForm/UI goi vao service o tang nay.
= khong nen biet chi tiet MC Protocol, MVS SDK, VisionPro SDK.

Infrastructure
= noi chuyen voi thiet bi/phu thuoc ben ngoai.
= PLC Mitsubishi, HIK MVS SDK, Cognex VisionPro nam o day.

UI
= WinForms.
= hien thi man hinh, nut bam, label, picturebox.
= goi service, khong nen xu ly hardware truc tiep.
```

Nguyen tac dang theo:

```text
UI -> Application Interface -> Application Service -> Domain Interface -> Infrastructure implementation
```

Vi du PLC:

```text
PlcPage
-> IMachineService
-> MachineService
-> IPlcClient
-> MitsubishiMcProtocolClient
```

Vi du Vision:

```text
VisionPage
-> IVisionService
-> VisionService
-> IVisionClient
-> HikCameraClient

VisionService
-> IVisionProcessor
-> CognexVisionProcessor
```

## 3. Dependency Injection

DI duoc cau hinh trong:

```text
VisionMachine.UI/Program.cs
```

Y tuong cua DI:

```text
Class khong tu new dependency.
Dependency duoc dang ky mot lan trong Program.cs.
Khi class can dung, constructor se nhan dependency vao.
```

Vi du:

```csharp
services.AddSingleton<IPlcClient, MitsubishiMcProtocolClient>();
services.AddSingleton<IMachineService, MachineService>();

services.AddSingleton<IVisionClient, HikCameraClient>();
services.AddSingleton<IVisionProcessor, CognexVisionProcessor>();
services.AddSingleton<IVisionService, VisionService>();
```

Y nghia:

```text
Ai can IPlcClient thi DI dua MitsubishiMcProtocolClient.
Ai can IVisionClient thi DI dua HikCameraClient.
Ai can IVisionProcessor thi DI dua CognexVisionProcessor.
```

Vi du `VisionService`:

```csharp
public VisionService(IVisionClient visionClient, IVisionProcessor visionProcessor)
{
    _visionClient = visionClient;
    _visionProcessor = visionProcessor;
}
```

`VisionService` khong can biet dang dung camera HIK hay camera hang khac.
No chi biet co mot `IVisionClient`.

## 4. Config AppSettings

File config nam o:

```text
VisionMachine.UI/appsettings.json
```

Hien dang co:

```json
{
  "Plc": {
    "IpAddress": "192.168.3.100",
    "Port": 2010
  },
  "PlcAddresses": {
    "TriggerCapture": "M100",
    "VisionBusy": "M101",
    "VisionOk": "M102",
    "VisionNg": "M103",
    "Reset": "M104"
  },
  "Robot": {
    "IpAddress": "192.168.0.10",
    "Port": 3000
  },
  "Vision": {
    "CameraIpAddress": "100.100.1.100",
    "NetworkInterfaceIp": "100.100.1.200",
    "CameraName": "MV-CE200-10GM",
    "VisionProJobPath": "D:\\CheckInspection.vpp"
  }
}
```

Chu y:

```text
CameraIpAddress
= IP cua camera HIK.

NetworkInterfaceIp
= IP card mang PC dang cam vao camera.

VisionProJobPath
= duong dan file .vpp cua Cognex VisionPro.
```

File `.csproj` cua UI co:

```xml
<Content Include="appsettings.json">
  <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
</Content>
```

Nghia la khi build, file goc:

```text
VisionMachine.UI/appsettings.json
```

se duoc copy xuong:

```text
VisionMachine.UI/bin/Debug/appsettings.json
```

App luc chay doc config tu thu muc output, nen sau khi sua config nen build lai.

## 5. JsonAppSettingsService

File:

```text
HVisionMachine.Infrastructure/Configuration/JsonAppSettingsService.cs
```

Dung de doc/ghi `appsettings.json` theo model `AppSettings`.

Luong doc config:

```text
Program.cs tao JsonAppSettingsService
-> dang ky vao DI
-> service/client inject JsonAppSettingsService
-> Load()
-> lay Plc/Vision config
```

Vi du `HikCameraClient`:

```csharp
var settings = _appSettingsService.Load();
var visionConfig = settings.Vision;
```

Vi sao dung service rieng?

```text
De doc/ghi config gom mot cho.
De UI hoac Infrastructure khong phai tu xu ly file JSON lung tung.
De sau nay co the doi sang IConfiguration/IOptions ma it anh huong code.
```

## 6. PLC

Interface:

```text
HVisionMachine.Domain/Interfaces/IPlcClient.cs
```

Implementation:

```text
HVisionMachine.Infrastructure/Plc/MitsubishiMcProtocolClient.cs
```

Dang dung:

```text
Mitsubishi Ethernet
MC Protocol
Q03UDV
3E binary frame
```

Luong connect PLC:

```text
PlcPage bam Connect
-> MachineService.ConnectAsync(plcConfig)
-> MitsubishiMcProtocolClient.ConnectAsync(plcConfig)
-> TcpClient.ConnectAsync(ip, port)
```

Luong read bit:

```text
ReadBitAsync("M1000")
-> ParseBitAddress()
-> BuildReadBitRequest()
-> SendAndReceiveAsync()
-> ValidateMcResponse()
-> tra ve true/false
```

Luong write bit:

```text
WriteBitAsync("M1000", true)
-> ParseBitAddress()
-> BuildWriteBitRequest()
-> SendAndReceiveAsync()
-> ValidateMcResponse()
```

Device code dang support:

```text
M = 0x90
X = 0x9C
Y = 0x9D
B = 0x9E
```

## 7. MVS SDK - HIK Camera

Camera:

```text
HIK MV-CE200-10GM
```

DLL MVS dang add:

```text
C:\Program Files (x86)\MVS\Development\DotNet\AnyCpu\net40\MvCameraControl.Net.dll
```

Reference nam trong:

```text
HVisionMachine.Infrastructure/HVisionMachine.Infrastructure.csproj
```

Dang dat:

```xml
<Reference Include="MvCameraControl.Net">
  <HintPath>C:\Program Files (x86)\MVS\Development\DotNet\AnyCpu\net40\MvCameraControl.Net.dll</HintPath>
  <Private>True</Private>
</Reference>
```

`Private=True` nghia la copy DLL ra output khi build.

File code:

```text
HVisionMachine.Infrastructure/Vision/HikCameraClient.cs
```

Luong connect camera:

```text
ConnectAsync()
-> Disconnect() neu dang co device cu
-> Load appsettings.json
-> lay CameraIpAddress va NetworkInterfaceIp
-> DeviceFactory.CreateDeviceByIp(cameraIp, networkInterfaceIp)
-> _device.Open()
-> _device.StreamGrabber.StartGrabbing()
-> Status = Connected
```

Neu khong co IP camera trong config thi fallback:

```text
DeviceEnumerator.EnumDevices()
-> lay camera dau tien
-> DeviceFactory.CreateDevice(devices[0])
```

Luong grab anh:

```text
GrabImageAsync()
-> TryGetFrameBitmap()
-> GetImageBuffer(1000, out frame)
-> frame.Image.ToBitmap()
-> FreeImageBuffer(frame)
-> tra Bitmap ve UI/Application
```

Rat quan trong:

```text
GetImageBuffer lay frame tu SDK.
FreeImageBuffer tra lai vung nho cho SDK.
Neu khong FreeImageBuffer, app co the leak memory.
```

## 8. VisionPro

Dang dung:

```text
Cognex VisionPro 9.0
```

File job:

```text
D:\CheckInspection.vpp
```

DLL Cognex dang add vao Infrastructure:

```text
Cognex.VisionPro.dll
Cognex.VisionPro.Core.dll
Cognex.VisionPro.CorePlus.dll
Cognex.VisionPro.ToolGroup.dll
Cognex.VisionPro.PMAlign.dll
Cognex.VisionPro.Blob.dll
Cognex.VisionPro.Caliper.dll
Cognex.VisionPro.CalibFix.dll
Cognex.VisionPro.ImageProcessing.dll
```

Duong dan:

```text
C:\Program Files\Cognex\VisionPro\ReferencedAssemblies\
```

Vi app chay x64 nen dung DLL trong:

```text
C:\Program Files\Cognex\
```

Khong dung:

```text
C:\Program Files (x86)\Cognex\
```

Neu dung sai x86/x64 co the gap:

```text
BadImageFormatException
Could not load file or assembly
Unable to load DLL
```

## 9. Cau Truc File VPP Can Co

File `.vpp` nen la:

```text
CogToolBlock
```

Terminal can co:

```text
Input:
InputImage : Cognex.VisionPro.ICogImage

Output:
Result : bool
```

Job hien tai da check duoc:

```text
InputImage : Cognex.VisionPro.ICogImage
Result     : bool
```

Tool trong job:

```text
CogPMAlignTool1
CogFixtureTool1
CogBlobTool1
```

Y nghia:

```text
PMAlign
= tim mark/pattern.

Fixture
= can toa do theo mark.

Blob
= tim vung loi/diem den/vung sang/doi tuong theo threshold.
```

## 10. CognexVisionProcessor

File:

```text
HVisionMachine.Infrastructure/Vision/CognexVisionProcessor.cs
```

Luong inspect:

```text
InspectAsync()
-> check camera connected
-> doc VisionProJobPath
-> load .vpp bang CogSerializer
-> ep thanh CogToolBlock
-> grab anh tu HIK camera
-> convert Bitmap sang CogImage8Grey
-> set vao InputImage
-> Run()
-> doc output Result
-> tra VisionResult OK/NG
```

3 dong quan trong nhat:

```csharp
var inputImage = new CogImage8Grey(bitmap);
_toolBlock.Inputs["InputImage"].Value = inputImage;
_toolBlock.Run();
```

Doc ket qua:

```csharp
bool isOk = Convert.ToBoolean(_toolBlock.Outputs["Result"].Value);
```

Ket qua tra ve:

```text
VisionResult.Ok(...)
VisionResult.Ng(...)
```

## 11. Vision Page UI

File:

```text
VisionMachine.UI/Pages/VisionPage.cs
```

Hien co cac nut:

```text
Connect
Disconnect
Grab Test
Inspect
Reset
```

Y nghia:

```text
Connect
= ket noi camera HIK.

Grab Test
= chup anh va hien thi len PictureBox.

Inspect
= chup anh, dua vao VisionPro .vpp, doc Result OK/NG.

Reset
= reset label ket qua tren UI.
```

Luong nut Inspect:

```text
btnInspect_Click
-> _visionService.InspectOnceAsync()
-> VisionService
-> CognexVisionProcessor
-> VisionResult
-> lblGrabResult hien OK/NG
-> lblMessage hien message
```

## 12. Debug Co Ban Trong Visual Studio

Phim debug can nho:

```text
F5         = chay tiep
F10        = step over, di tung dong nhung khong chui vao ham
F11        = step into, chui vao ham
Shift+F11  = step out, thoat khoi ham hien tai
```

Cua so hay dung:

```text
Locals
Watch
Call Stack
Immediate Window
Output
Exception Settings
```

Cach dat breakpoint:

```text
Click vao le trai dong code.
Cham do xuat hien la breakpoint.
Chay F5 thi chuong trinh dung o do.
```

## 13. Debug DI

Dat breakpoint o:

```text
VisionMachine.UI/Program.cs
```

Tai:

```csharp
var services = ConfigureServices();
```

Va:

```csharp
Application.Run(serviceProvider.GetRequiredService<MainForm>());
```

Can xem:

```text
DI co dang ky IVisionClient chua?
DI co dang ky IVisionProcessor chua?
DI co dang ky IVisionService chua?
MainForm co resolve duoc khong?
```

Neu loi DI thuong gap:

```text
Unable to resolve service for type ...
```

Nghia la quen dang ky service trong `Program.cs`.

## 14. Debug Config

Dat breakpoint trong:

```text
JsonAppSettingsService.Load()
```

Can xem:

```text
_filePath dang tro den file nao?
File co ton tai khong?
settings.Plc co null khong?
settings.Vision co null khong?
settings.Vision.CameraIpAddress dung khong?
settings.Vision.NetworkInterfaceIp dung khong?
settings.Vision.VisionProJobPath dung khong?
```

Chu y:

```text
Khi app chay, no doc appsettings.json o bin/Debug.
Neu sua file goc ma chua build, bin/Debug co the chua cap nhat.
```

## 15. Debug Camera HIK

Dat breakpoint trong:

```text
HikCameraClient.ConnectAsync()
```

Tai cac dong:

```csharp
var settings = _appSettingsService.Load();
_device = DeviceFactory.CreateDeviceByIp(...);
int openResult = _device.Open();
int grabResult = _device.StreamGrabber.StartGrabbing();
```

Can xem:

```text
CameraIpAddress = ?
NetworkInterfaceIp = ?
_device co null khong?
openResult co bang 0 khong?
grabResult co bang 0 khong?
Status la gi?
```

Nguyen tac SDK:

```text
0 = thanh cong
khac 0 = loi
```

Neu connect fail:

```text
Kiem tra MVS da dong chua.
Kiem tra camera co cung dai mang voi PC khong.
Kiem tra IP PC Ethernet co dung NetworkInterfaceIp khong.
Kiem tra app dang chay x64 khong.
```

## 16. Debug Grab Image

Dat breakpoint trong:

```text
HikCameraClient.TryGetFrameBitmap()
```

Tai:

```csharp
int grabResult = _device.StreamGrabber.GetImageBuffer(1000, out frame);
return frame.Image.ToBitmap();
_device.StreamGrabber.FreeImageBuffer(frame);
```

Can xem:

```text
grabResult = ?
frame co null khong?
frame.Image co null khong?
bitmap width/height bao nhieu?
```

Neu Connect OK nhung Grab fail:

```text
Co the camera dang trigger mode, chua co trigger.
Co the exposure qua toi/qua dai.
Co the StartGrabbing chua thanh cong.
Co the camera dang bi phan mem khac giu.
```

## 17. Debug VisionPro

Dat breakpoint trong:

```text
CognexVisionProcessor.InspectAsync()
```

Tai:

```csharp
string jobPath = GetVisionProJobPath();
LoadToolBlockIfNeeded(jobPath);
using (Bitmap bitmap = await _visionClient.GrabImageAsync())
var inputImage = new CogImage8Grey(bitmap);
SetInputImage(inputImage);
_toolBlock.Run();
bool isOk = ReadInspectionResult();
```

Can xem:

```text
jobPath dung khong?
File.Exists(jobPath) co true khong?
_toolBlock co null khong?
_toolBlock.Inputs co InputImage khong?
_toolBlock.Outputs co Result khong?
bitmap co null khong?
Run co exception khong?
Result.Value la true hay false?
```

Neu app tra NG:

```text
Camera chua connected.
Grab image fail.
VisionProJobPath rong.
File .vpp khong ton tai.
.vpp khong phai CogToolBlock.
InputImage sai type.
Tool trong .vpp chay fail.
Result trong .vpp dang false.
```

## 18. Script Check VPP

File:

```text
tools/CheckVisionProJob.ps1
```

Dung de check nhanh file `.vpp`.

Lenh:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\CheckVisionProJob.ps1 -JobPath "D:\CheckInspection.vpp"
```

Output can thay:

```text
Loaded type: Cognex.VisionPro.ToolBlock.CogToolBlock
INPUT Name=InputImage Type=Cognex.VisionPro.ICogImage
OUTPUT Name=Result Type=bool
```

Neu input dang la bool:

```text
VisionPro terminal sai type.
Can sua InputImage thanh ICogImage.
```

## 19. Huong Code Tiep Theo

Sau khi VisionPro inspect duoc OK/NG, nen lam tiep theo thu tu:

```text
1. Hien thi anh last grab sau khi bam Inspect.
2. Hien thi message chi tiet tu VisionPro.
3. Ghi ket qua OK/NG ve PLC.
4. Tao cycle tu PLC trigger.
5. Them Busy bit.
6. Them Error bit.
7. Them log result.
8. Them model/job management.
9. Them engineer mode de load/save .vpp.
10. Sau cung moi nhung VisionPro editor vao app neu can.
```

## 20. Nguyen Tac Khi Code Tiep

Nen giu:

```text
UI chi hien thi va goi service.
Application service xu ly luong nghiep vu.
Infrastructure moi noi chuyen SDK/hardware.
Config doc tu appsettings.json.
Khong new truc tiep class hardware trong UI.
Khong de PLC/camera/Cognex code nam trong button click.
```

Vi du dung:

```text
Button click
-> _visionService.InspectOnceAsync()
```

Khong nen:

```text
Button click
-> new HikCameraClient()
-> new CogToolBlock()
-> run PLC/camera/Cognex truc tiep
```

## 21. Loi Thuong Gap

### DLL not found

```text
Could not load file or assembly ...
```

Kiem tra:

```text
DLL co trong bin/Debug khong?
Reference Copy Local/Private dung chua?
May co cai runtime SDK/license chua?
```

### BadImageFormatException

Thuong do sai x86/x64.

Kiem tra:

```text
UI x64
Infrastructure x64
VisionPro DLL x64
MVS runtime phu hop
```

### Camera connect fail

Kiem tra:

```text
MVS dang mo khong?
IP camera dung khong?
IP PC Ethernet dung khong?
Firewall/network co chan khong?
Camera co cung subnet khong?
```

### VisionPro NG

Kiem tra:

```text
Anh co dung sang/focus khong?
PMAlign da train chua?
ROI dung chua?
Blob threshold dung chua?
Output Result trong .vpp co duoc gan dung logic khong?
```

## 22. Tom Tat Mot Cau

Project nay dang di theo huong:

```text
WinForms UI + DI + appsettings.json + PLC MC Protocol + HIK MVS SDK + Cognex VisionPro ToolBlock
```

Va luong vision chinh la:

```text
Connect camera
-> Grab Bitmap
-> Convert CogImage8Grey
-> Set InputImage
-> Run .vpp
-> Read Result
-> Show OK/NG
```
Lenh CMD Add file VPP :powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\CheckVisionProJob.ps1 -JobPath "D:\VisionJobs\CheckInspection.vpp"