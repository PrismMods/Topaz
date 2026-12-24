<div align="center">

  [English](README.md) | 한국어
  
  # Topaz
 
  **A Dance of Fire and Ice** (3.3 이상)용 오버레이 / 편의성(QoL) 모드 — **Quartz**의 라이트(lite) 버전입니다.
  
  [![Latest Release](https://img.shields.io/github/v/release/PrismMods/Topaz?include_prereleases&sort=date&label=release&logo=github&style=flat-square)](https://github.com/PrismMods/Topaz/releases/latest)
  [![Downloads](https://img.shields.io/github/downloads/PrismMods/Topaz/total?style=flat-square&logo=github&label=downloads)](https://github.com/PrismMods/Topaz/releases)
</div>
<br>

- 설정 가능한 인게임 통계 오버레이: 진행도, 정확도, X-정확도, BPM, 타일 BPM, 타이밍 스케일, 판정, 콤보, 시도 횟수, FPS
- 커스터마이즈 가능한 키 뷰어: 키 레인, 고스트 키, 손/발 프리셋, 키별 및 전체 입력 횟수
- 키 리미터 및 채터링 차단
- 게임 전체 커스텀 폰트: 게임 자체 텍스트(메뉴, HUD, 레벨 제목)와 모드 UI의 글꼴 교체 (`.ttf`/`.otf` 파일을 `…/Topaz/Fonts/`에 넣고 설정에서 선택 가능)
- 게임 UI 편집기: 개별 게임 HUD 요소를 이동·크기 조절·숨기기·굵기 변경 (사망 %, 축하 문구, 카운트다운, 판정선, 자동 플레이 텍스트 등)
- UI 숨기기 토글 (HUD, 판정선, 자동 플레이 텍스트/아이콘, 실패 방지 아이콘, 난이도 아이콘, 판정 텍스트, 곡 제목, 알파/베타 빌드 텍스트)
- 성능 최적화 및 편의 기능: 인게임 로그, 원클릭 강제 새로고침

ADOFAI 2.9.8에서는 [Topaz 1.3.6](https://github.com/PrismMods/Topaz/releases/tag/v1.3.6)을 사용하십시오. 새 메뉴는 3.3 이상에서만 동작합니다.

테스트 환경:

- macOS 26.5, ADOFAI v3.4.0
- Arch Linux, 커널 7.0, ADOFAI v3.4.0

## 설치

1. 인게임 UMM 메뉴에서 Topaz가 활성화되어 있는지 확인하세요.
2. [Releases](https://github.com/QuartzTeam/Topaz/releases)에서 최신 `Topaz.zip`을 다운로드하세요.
3. `…/A Dance of Fire and Ice/Mods/`에 압축을 해제하세요.
4. 게임을 실행하고 모드 메뉴에서 **Topaz**를 켜세요.

### MelonLoader를 사용하는 경우

MelonLoader용 빌드는 `ML-Topaz.zip`으로 따로 있습니다. 두 빌드를 함께 설치하지 말고 하나만 설치하세요.

1. MelonLoader를 설치하세요. 맥과 리눅스에서는 [Celestine Client](https://github.com/PrismMods/CelestineClient/releases/latest)가 설치해 줍니다. UMMBridge는 필요 없습니다.
2. [Releases](https://github.com/PrismMods/Topaz/releases)에서 최신 `ML-Topaz.zip`을 다운로드하세요.
3. 게임을 한 번 실행한 다음 종료하세요. 이때 MelonLoader가 `Mods` 폴더를 만듭니다. Steam에서 **A Dance of Fire and Ice**를 우클릭하고 **관리**, **로컬 파일 보기**를 차례로 누르면 게임 폴더가 열립니다.
4. 압축 파일을 열고 그 안의 `Mods` 폴더를 여세요. `Topaz.dll`과 `TopazFiles`가 들어 있습니다.
5. 이 두 항목을 게임 폴더의 `Mods` 폴더에 복사하세요. 압축 파일의 `Mods` 폴더를 통째로 복사하지 마세요. 맥에서는 기존 `Mods` 폴더가 통째로 바뀌어 다른 모드가 모두 사라집니다.
6. 게임을 실행하고 **Alt+T**를 눌러 설정을 여세요.

설정, 프로필, 폰트는 `UserData/Topaz`에 저장되며 업데이트해도 그대로 남습니다. 처음 실행할 때 Unity Mod Manager용 Topaz의 파일을 복사해 오고, `UMMMods`에 있는 그 Topaz는 꺼 둡니다.

되돌리려면 게임을 종료하고 `Mods`에서 `Topaz.dll`과 `TopazFiles`를 지운 다음 `Topaz.zip`을 다시 설치하세요. 예전 설정이 그대로 남아 있으며, MelonLoader용 빌드에서 바꾼 내용은 `UserData/Topaz`에 남습니다.

## 참고 사항

- **비공식 프로젝트.** Topaz 프로젝트는 7th Beat Games가 만들지 않았으며, 제휴 관계도 없습니다.
- **안정성.** 모드와 모드 로더는 게임을 튕기게 하거나 불안정하게 만들 수 있습니다. 게임이 업데이트되면 모드 로더를 제거하고, 사용하는 모드가 새 버전을 지원할 때 다시 설치하세요.
- **AI 사용 비중 높음(Major AI use).** 이 프로젝트의 코드와 문서 상당 부분을 AI 도구로 작성했습니다. 방향 결정, 검토, 테스트는 사람이 합니다.

개발자 참고 문서는 [REFERENCE.md](REFERENCE.md)를 확인하세요.
