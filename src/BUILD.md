# 설치기 빌드와 파일 검증

이 폴더에는 배포한 Windows 설치기의 소스가 있습니다. 한글 패치 데이터는 릴리스 ZIP의 `Sorcery.skp`에 들어 있습니다. 원작 설치 파일이나 개인용 한글판이 저장소에 들어가지 않도록 분리했습니다.

## 설치기만 다시 빌드하기

64비트 Windows의 .NET Framework 4.8과 Visual Studio의 C# 컴파일러를 사용합니다. Visual Studio 개발자 명령 프롬프트에서 저장소 루트로 이동하세요. 아래 명령은 빈 `out` 폴더를 사용합니다. 명령 프롬프트용 명령입니다.

```bat
mkdir out
csc /nologo /langversion:7.3 /deterministic+ /utf8output /codepage:65001 /platform:x64 /optimize+ /debug- /warn:4 /warnaserror+ /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /target:winexe /resource:INSTALL.ko.txt,Guide /win32icon:src/compass.ico /win32manifest:src/app.manifest "/out:out/소서리 한글 패치.exe" src/Bundle.cs src/Raster.cs src/Installer.cs src/Wizard.cs
```

공식 릴리스 ZIP에서 `Sorcery.skp`, `support/sorcery-codec.dll`, `INSTALL.ko.txt`, `ThirdParty.txt`를 같은 구조로 `out`에 복사합니다. 아이콘은 `Compass.cs`로 만든 것입니다. 설치기와 별도로 실행 파일로 컴파일한 뒤 새 아이콘의 경로를 첫 인자로 넘기면 됩니다. 컴파일러와 SDK가 다르면 바이너리 해시가 달라질 수 있습니다.

1.0.0은 Visual Studio 2026 Build Tools 18.10.3, Roslyn 5.10, MSVC 14.51.36231을 사용했습니다. 같은 환경에서 새 폴더에 소스와 아래 라이브러리를 준비해 다시 빌드한 결과, 설치기와 시작 파일 3개, 그림 변환 모듈의 SHA-256이 배포본과 일치했습니다.

## 저장 계승용 시작 파일

[src/launcher](launcher)에는 편별로 게임을 여는 프로그램의 소스가 있습니다. `Profile.cs`는 원본과 한글판의 저장 위치를 구분합니다. `AutoBridge32.cs`는 편 간 계승을 준비하고, `GateRecovery33.cs`는 1편 결산을 중단했을 때 마지막 이동을 복구할 수 있는지 확인합니다. 1·2편은 게임 하나에 들어 있어 이 프로그램에도 파일 하나를 사용합니다.

빌드를 재현하려면 컴파일러가 사용할 문자 인코딩을 UTF-8로 설정하세요. 저장소 루트에서 빈 출력 폴더를 대상으로 다음 명령을 실행합니다. 직접 빌드한 실행 파일은 검증용으로 따로 보관하세요. 설치 후의 한글판 폴더에 덮어쓰면 파일 검증에 실패할 수 있습니다.

```bat
set "FLAGS=/nologo /langversion:7.3 /deterministic+ /utf8output /codepage:65001 /platform:anycpu /optimize+ /debug- /target:winexe /warn:4 /warnaserror+ /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /win32icon:src/compass.ico"
csc %FLAGS% /define:GATE33 "/out:out/1·2편 시작.exe" src/launcher/AutoBridge32.cs src/launcher/Profile.cs src/launcher/GateRecovery33.cs
csc %FLAGS% /define:CHAPTER3 "/out:out/3편 시작.exe" src/launcher/AutoBridge32.cs src/launcher/Profile.cs
csc %FLAGS% /define:CHAPTER4 "/out:out/4편 시작.exe" src/launcher/AutoBridge32.cs src/launcher/Profile.cs
```

## 그림 변환 모듈을 직접 빌드하기

사용한 원본 파일의 SHA-256은 [native-sha256.txt](native-sha256.txt)에 있습니다. 아래 작업은 로컬 빌드가 필요한 경우에만 수행합니다.

1. 별도 빌드 폴더에 [texture2ddecoder의 Crunch 헤더](https://github.com/K0lb3/texture2ddecoder/tree/master/src/Texture2DDecoder/crunch) `crn_decomp.h`와 `crnlib.h`를 준비합니다.
2. [zlib v1.3.1](https://github.com/madler/zlib/tree/v1.3.1)의 파일 중 목록에 있는 파일을 같은 폴더에 둡니다. `LICENSE`는 `LICENSE.zlib`로 이름만 바꿨습니다. 원본 줄바꿈을 유지하고 위 해시와 대조하세요.
3. Visual Studio x64 Native Tools 명령 프롬프트에서 빌드 폴더로 이동합니다. 아래의 `..\src` 부분은 실제 소스 위치에 맞추세요.

```bat
cl /nologo /O2 /MT /EHsc /utf-8 /Brepro /GS /guard:cf /D_CRT_SECURE_NO_WARNINGS /DNDEBUG /I. /LD "..\src\Codec.cpp" adler32.c compress.c crc32.c deflate.c trees.c zutil.c /Fe:sorcery-codec.dll /link /INCREMENTAL:NO /DYNAMICBASE /NXCOMPAT /GUARD:CF /Brepro
```

빌드 기준은 MSVC x64 14.51.36231입니다. 배포한 설치기는 배포 DLL의 SHA-256을 확인한 다음 로드합니다. 자체 모듈을 사용하려면 검증한 자체 빌드의 해시에 맞춰 `Bundle.cs`의 `Pin.Codec`을 지정하고 자신의 설치기도 함께 빌드해야 합니다.

## 데이터 처리

- 설치 전에 패치 파일과 카탈로그, 선택한 각 편의 원본, 지정한 후커 파일을 SHA-256으로 대조합니다. ZIP에서 경로를 추출하지 않고 내부 목록에 등록한 항목만 읽습니다.
- 원본에서 바뀌지 않은 구간은 로컬에서 복사합니다. 수정된 그림은 원본의 압축을 풀어 블록이나 화소 단위의 차이를 적용합니다. PNG와 일부 텍스트에는 압축기에 따라 결과가 달라지지 않도록 저장 형식을 재현하는 정보가 있습니다.
- 새 파일은 설치할 위치에 임시 폴더를 만들어 조립합니다. 결과 해시가 일치한 후에만 최종 폴더 이름을 붙입니다. 글꼴 설정은 시스템에 있는 글꼴을 확인한 뒤 반영합니다. 설치 확인은 게임을 실행하지 않습니다.
- 원본 실행 파일에 적용되는 차이는 한글판의 저장 경로를 분리하는 이름 일곱 바이트입니다. 시작 파일은 저장 준비를 담당합니다. 후커 원본은 [개발자 저장소](https://github.com/psychommuhalo/SorceryFontHook)에서 확인할 수 있습니다. 한글판용 후커의 변경분은 패치 데이터로 제공합니다.

Crunch Library Copyright (c) 2010-2016 Richard Geldreich, Jr. 전체 고지는 [ThirdParty.txt](../ThirdParty.txt)에 있습니다.
