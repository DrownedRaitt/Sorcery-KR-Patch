# 소서리! 1~4편 한글 패치

Steve Jackson의 게임북을 바탕으로 inkle이 만든 **Sorcery!** Steam판을 우리말로 즐길 수 있는 비공식 팬 패치입니다. 원하는 편만 골라 별도 폴더에 한글판을 만들 수 있습니다.

**[한글판 화면과 설치 안내](https://drownedraitt.github.io/Sorcery-KR-Patch/)**　·　[패치 ZIP 받기 · 1.0.0](https://github.com/DrownedRaitt/Sorcery-KR-Patch/releases/download/v1.0.0/Sorcery-KR-Patch-v1.0.0.zip)　·　[버전별 기록](https://github.com/DrownedRaitt/Sorcery-KR-Patch/releases)

[![소서리 3편의 지도 위에서 다섯 개의 이동 깃발 사이에 선 모험가](docs/assets/book-3-1.webp)](https://drownedraitt.github.io/Sorcery-KR-Patch/#journey)

## 시작하기

1. Windows 10·11 64비트에서 보유한 Steam 게임을 설치한 뒤 게임을 종료해 주세요. 1편과 2편은 한 제품입니다. 설치기에는 .NET Framework 4.8이 필요합니다.
2. 릴리스에서 **`Sorcery-KR-Patch-v1.0.0.zip`**을 받아 압축을 모두 풉니다. GitHub가 제공하는 소스 코드 ZIP에는 패치 데이터가 없습니다.
3. `소서리 한글 패치.exe`를 열고 설치할 편의 원본 경로와 한글판을 만들 위치를 확인합니다. 전체 설치 시 약 2 GB의 여유 공간이 필요합니다.
4. 글꼴 도구를 GitHub에서 받거나 [지정된 SorceryFontHook.zip](https://github.com/psychommuhalo/SorceryFontHook/releases/download/release-2026-12-18/SorceryFontHook.zip)을 그대로 선택합니다. **한글판 만들기**를 누릅니다.
5. Steam에 로그인하고 새 `Sorcery-KR-1.0.0` 폴더의 **1·2편 시작**, **3편 시작**, **4편 시작** 중 하나를 엽니다. Steam 라이브러리의 플레이 버튼을 누르면 기존 원본이 열립니다.

본래 설치한 Steam 게임은 그대로 유지됩니다. 원본을 수정한 모드가 있거나 지원하는 빌드와 파일이 다르면 설치를 중지합니다. 기존 모드와 저장을 먼저 백업해 주세요.

| Steam 제품 | 모험 | 확인한 빌드 |
| --- | --- | --- |
| [Sorcery! Parts 1 and 2](https://store.steampowered.com/app/411000/) | 샤무탄티 구릉지 · 함정의 항구도시 카레 | 1613743 |
| [Sorcery! Part 3](https://store.steampowered.com/app/445040/) | 일곱 뱀 | 1613745 |
| [Sorcery! Part 4](https://store.steampowered.com/app/504800/) | 왕들의 왕관 | 1613747 |

## 파일 확인

개인 제작으로 코드 서명이 없는 설치기입니다. 다운로드한 ZIP의 크기는 64,126,426바이트입니다. PowerShell에서 파일이 있는 폴더를 열고 다음 명령을 실행해 SHA-256이 아래 값과 일치하는지 확인하세요.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath ".\Sorcery-KR-Patch-v1.0.0.zip"
```

```text
7c314948d6cfcbeb62669b431f8368a2ba809cb29d8c96968a17524b8f7011d9
```

설치한 뒤에는 설치기의 **설치 확인**으로 한글판 폴더를 검사할 수 있습니다. [설치와 제거 설명서](INSTALL.ko.txt) · [자주 묻는 질문](https://drownedraitt.github.io/Sorcery-KR-Patch/#help)

## 저장과 다음 편

게임을 닫고 파일 탐색기 주소창에 `%LOCALAPPDATA%\inkle\WKOA032`를 붙여 넣으면 한글판의 로컬 저장 폴더를 찾을 수 있습니다. 이 폴더 전체를 별도로 복사해 두세요. 한글판을 처음 실행하기 전에는 폴더가 없을 수 있습니다.

- 1편에서 2편으로는 게임 안에서 이어집니다. 1편 결산 도중 종료했다면 시작 파일을 다시 여세요. 복구 조건이 맞을 때 마지막 이동 직전으로 돌아갑니다.
- 2편과 3편에서는 결산과 제작진 화면까지 마치고 게임을 닫으세요. 다음 편의 시작 파일을 열고 부제를 누른 뒤 인물 아래의 **이 기기의 저장 파일 사용**을 고르세요. 인물을 먼저 고르면 새 모험을 시작합니다. 기존 진행과 충돌하는 경우 자동으로 덮어쓰지 않습니다.
- 다른 PC로 옮기거나 4편을 마치고 1편의 새 게임+를 해금하는 방법은 [저장과 클라우드 안내](https://drownedraitt.github.io/Sorcery-KR-Patch/#cloud)를 확인하세요. 원작 자체의 분석 통신이 발생할 수 있습니다.

## 번역과 변경 사항

네 편의 이야기와 선택지, 메뉴, 지도 지명, 주문서, 주사위 대화를 옮겼습니다. 주문의 세 글자 기호와 일부 비문, 로고, 제작진 표기와 일부 소개 문구는 원문으로 남겼습니다. 체력 수치와 시스템 안내에는 ‘체력’을 쓰고, 대화와 서술에서는 문맥에 따라 ‘기력’도 사용합니다.

문장 조각이 합쳐지는 순서와 분기 조건을 영어 원문과 대조했습니다. 실제 게임 화면 확인에는 조건을 설정한 시험도 포함됩니다. 모든 경로를 처음부터 끝까지 플레이한 것은 아닙니다. 앞서 저장된 문장에는 당시 번역이 남아 있을 수 있습니다.

2편에서 정령에게 치유를 빌어도 역병이 남던 동작을 수정했습니다. 이 변경은 이미 마친 기도에 소급되지 않습니다. 기도 직후에 게임을 닫으면 회복한 상태가 저장되지 않을 수 있습니다. 다음 장소로 이동해 자동 저장된 뒤 종료해 주세요.

화면 크기에 따라 달라지는 깃발, 기도 버튼과 말풍선의 글자도 조정했습니다. [1.0.0 변경 내역](CHANGELOG.md)

## 문제를 발견했다면

[번역과 화면 제보](https://github.com/DrownedRaitt/Sorcery-KR-Patch/issues/new?template=translation.md) · [설치와 계승 문의](https://github.com/DrownedRaitt/Sorcery-KR-Patch/issues/new?template=setup.md) · [기존 제보](https://github.com/DrownedRaitt/Sorcery-KR-Patch/issues)

같은 선택지도 이전 행동과 소지품에 따라 달라집니다. 몇 편인지, 어디에서 어떤 선택을 했는지, 화면에는 뭐라고 나왔는지 알려 주시면 재현에 도움이 됩니다. 제보는 공개됩니다. 계정 이름, 저장 코드, 개인 경로와 다른 창은 먼저 가려 주세요. 제목에 반전이나 퍼즐의 답을 쓰지 마세요.

## 제작과 고지

- Steve Jackson의 게임북과 inkle의 게임에 대한 권리는 각 권리자에게 있습니다. 이 한글 패치는 비공식 팬 프로젝트입니다.
- 글꼴 표시에는 psychommuhalo의 [SorceryFontHook](https://github.com/psychommuhalo/SorceryFontHook)을 사용합니다. 한국어 지원과 3·4편 적용은 이 프로젝트에서 작업했습니다.
- [설치기와 시작 파일 소스](src/BUILD.md) · [사용 도구와 라이선스 고지](ThirdParty.txt) · [홈페이지 제목용 송명체의 라이선스](docs/assets/songmyung-OFL.txt)

설치가 끝난 한글판 폴더에는 원작 파일이 들어 있습니다. 다른 사람에게 소개할 때는 [배포 페이지 주소](https://drownedraitt.github.io/Sorcery-KR-Patch/)를 공유해 주세요.
