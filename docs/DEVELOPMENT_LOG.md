# 개발 기록

## 2026-11-30 · 초기 프로젝트 문서 구성

| 항목 | 기록 |
| --- | --- |
| 목적 | Unity 개발 착수 전에 Short Game MVP의 학습 목표, 계산 범위, 검증 원칙, 단계별 완료 기준을 정리했다. |
| 기준 상태 | 로컬 저장소의 `main`에서 시작했다. 작업 전 Git 상태는 깨끗했고 추적 파일은 README와 Unity용 `.gitignore` 두 개였다. |
| 문서 변경 | 영문 [README](../README.md)를 갱신하고 [AI 작업 규칙](../AGENTS.md), [프로젝트 정의](PROJECT_DEFINITION.md), [요구사항](REQUIREMENTS.md), [아키텍처](ARCHITECTURE.md), [로드맵](ROADMAP.md), 이 기록을 작성했다. |
| 주요 합의 | Challenge 중심의 그린 주변 학습, 공통 Pure C# 하이브리드 엔진, 홀아웃까지의 기대 타수 및 전략 비교, 데이터 근거 등급 L0–L3를 문서화했다. |
| 미결정 | Unity 세부 버전과 빌드 환경, 물리·확률·후속 샷 모델, 실측 자료와 검증 기준, 모바일 지원 기준, 후속 모드의 출시 범위를 DEC-01부터 DEC-07까지 등록했다. |
| 단계 상태 | 초기 기획 문서 작성. v0.0 환경 구축과 애플리케이션 구현·실행 검증은 후속 작업이다. |
| 문서 검토 | 7개 파일의 UTF-8 인코딩, 내부 링크 22개, 요구사항 15개와 미정 사항 7개의 ID 고유성 및 로드맵 연결을 확인했다. 10개 버전의 순서와 완료 기준을 검토했다. |
| Git 검토 | 변경 범위는 README 수정 1개와 신규 문서 6개다. 기존 Unity용 `.gitignore`의 SHA-256 값은 작업 전후 동일했다. |

## 2026-11-30 · Step 0.2 초기 문서 최종 검토

| 검토 항목 | 결과와 근거 |
| --- | --- |
| Git 작업 규칙 | 일상적인 Commit·Push를 Codex에 위임하도록 개별 승인 규칙을 교체했다. 범위 내 변경 선별, 검토·테스트 통과, Conventional Commits, 검증 실패 시 중단, 파괴적 작업의 사전 승인 조건을 명시했다. |
| 문서 일관성 | 7개 문서의 범위를 대조했다. Challenge 중심의 그린 주변 MVP, 공통 Pure C# 코어와 Unity 시각화의 역할, 홀아웃까지의 타수 비교, L0–L3 데이터 근거가 일치했다. |
| 추적성과 미정 사항 | 요구사항 15개와 미정 사항 7개에 중복·미정의 ID가 없었다. DEC-07이 로드맵의 MVP 이후 설명에만 있어 첫 출시 화면 범위를 언제 결정할지 모호했다. v1.0 인수 검토에 해당 결정을 연결하고, Virtual Round와 Web 출시 시점은 후속 결정으로 남겼다. 수정 후 22개 ID 모두 단계별 표에서 추적된다. |
| 파일 검증 | 7개 문서의 UTF-8 인코딩과 내부 링크 22개를 확인했다. 문서 본문 검토와 인증 정보·개인 식별 정보 패턴 검사에서 노출을 발견하지 않았다. 기존 Unity용 `.gitignore`의 SHA-256은 초기값과 일치했다. |
| 검증 범위 | 이번 단계는 문서 검증으로 마무리한다. 로드맵 v0.2의 물리 엔진 개발은 별도 단계이며, 앱 실행 테스트는 이번 범위에 포함되지 않는다. |

## 2026-12-01 · Step 0.7 Unity URP 프로젝트 초기화

작업 시작 시 `main`은 `0a78b68`이고 작업 트리는 깨끗했다. 초기 기준 버전은 Unity 6.6이다. Unity 6.7 LTS로의 전환은 출시 후 별도로 검토한다(DEC-01).

| 환경 | 실제 설치 및 확인 결과 |
| --- | --- |
| Unity | Hub 4.0.2(Windows 앱 패키지), Editor `6000.6.11f1`, 리비전 `34837772f4f8`. Editor 실행 파일은 `C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe`에 있다. |
| Android SDK | Editor 디렉터리 기준 `Data/PlaybackEngines/AndroidPlayer/SDK`. 플랫폼 `android-34`, `android-36`, `android-37.0`의 android.jar, Build Tools 36.0.0, Command-line Tools 21.0, Platform Tools 37.0.1(ADB 1.0.41)을 확인했다. |
| Android NDK·JDK | 같은 AndroidPlayer 아래 `NDK`의 r27c(27.2.12479018)와 Clang 실행 파일, `OpenJDK`의 Temurin 17.0.21+9 및 javac 17.0.21을 확인했다. |
| 기타 도구 | WebGLSupport 모듈 및 빌드 도구 디렉터리, Visual Studio Community 2026 18.12.1, VS Code 1.146.0(x64), C# 2.160.4, C# Dev Kit 3.40.215, Unity 확장 1.3.2를 확인했다. |
| 독립 .NET 환경 | `C:\Program Files\dotnet\sdk`에 10.0.404 및 11.0.100이 설치되어 있다. 저장소 루트에서 `dotnet --version`은 10.0.404다. `global.json`은 같은 기능 밴드의 최신 패치만 허용하고 시험판은 제외한다. |

| 검증 항목 | 방법과 결과 |
| --- | --- |
| 공식 템플릿 | 지정 Editor에 동봉된 `com.unity.template.urp-blank` 17.2.6(`3D URP`)의 메타데이터와 프로젝트 데이터를 확인했다. 기본 Scene은 `Assets/Scenes/SampleScene.unity`이며 빌드 목록에서 활성화되어 있다. |
| URP·테스트 정적 확인 | 템플릿 manifest의 URP 17.6.0과 잠금 파일 버전이 일치한다. Quality 설정이 Android에서 Mobile_RPAsset, Standalone에서 PC_RPAsset의 GUID를 참조한다. 잠금 파일과 설치된 Editor 모두 Unity Test Framework 1.8.0을 포함한다. |
| Unity 생성 시도 | 별도 임시 경로에 `-batchmode -createProject … -cloneFromTemplate …`를 실행했다. Editor가 유효한 라이선스를 찾지 못해 코드 198로 임포트 전에 종료했다. 생성 시도의 로그와 Temp는 저장소 외부에 있다. |
| .NET 호환 검사 | 임시 프로젝트에서 추가 패키지 소스 없이 `netstandard2.1` 라이브러리를 빌드하고 `net10.0` 호스트에서 참조·호출했다(종료 코드 0). 프로젝트용 NUnit 테스트는 후속 구성 대상이다. SDK 첫 실행 과정에서 로컬 ASP.NET Core HTTPS 개발 인증서 설치가 출력되었다. |
| Git 확인 | 템플릿의 에셋과 폴더에 대응하는 .meta를 확인했다. 기존 Unity용 .gitignore의 해시는 초기값과 일치한다. Git 규칙상 Assets·.meta, manifest·잠금 파일, ProjectSettings는 추적 대상이며 Library, Temp, Logs, UserSettings는 제외된다. |
| 첫 시도 판정 | 코드 198로 임포트 전에 중단했고 당시에는 Commit·Push를 보류했다. |

### Personal 라이선스 갱신 후 재검증

| 항목 | 결과 |
| --- | --- |
| 라이선스 | Hub 재로그인 및 Personal 갱신 후 비관리자 Windows 사용자 세션에서 Editor를 재시도했다. Hub와 Licensing Client도 같은 계정·세션에서 실행 중이었다. 배치 로그에는 클라이언트 검증 및 액세스 토큰 관련 경고가 있었지만 라이선스 갱신 성공이 기록됐고, 생성·테스트·최종 임포트가 모두 코드 0으로 끝났다. |
| 생성·통합 | Editor가 별도 임시 프로젝트에 공식 `com.unity.template.urp-blank@17.2.6`을 생성했다. 비어 있는 대상 경로에 `Assets/`, `Packages/`, `ProjectSettings/`만 복사했다. 템플릿 라이선스 고지는 [원본 고지 사본](UNITY_TEMPLATE_LICENSE.md)에 보존했다. |
| 실제 Editor 테스트 | 저장소 루트를 Android 타깃으로 열어 Unity Test Framework 1.8.0 EditMode 검사 3개를 실행했다(통과 3, 실패 0, 건너뜀 0). Android 지원 및 활성 타깃과 컴파일 상태, Mobile·PC 품질 프리셋의 실제 URP 에셋, 기본 빌드 Scene의 로드와 카메라를 확인했다. |
| 최종 재임포트 | 임시 검사 코드와 전용 .meta를 저장소 밖으로 옮긴 뒤 같은 타깃으로 다시 열어 정상 종료했다. 세 실행 로그 모두 C# 컴파일 오류 0건이었다. 배치 모드의 Scene 로드 검사만 수행했고 화면 출력 품질은 평가하지 않았다. |
| Git 관리 | Unity가 생성한 원본과 최종 `Assets/` 38개, `Packages/` 2개, `ProjectSettings/` 28개 파일의 내용이 일치했다. 에셋·폴더에 대응하는 고유 GUID 22개와 manifest·잠금 파일의 의존성 56개를 검증했다. 패키지 출처는 Editor 내장 또는 공식 Unity 레지스트리다. 공개 대상에서 인증 정보·개인 경로를 발견하지 않았고, 캐시·테스트 로그·IDE 생성 파일은 제외했다. |
| Step 0.7 판정 | URP 초기화 및 개발 환경 검증 통과. Android 실기기 빌드·배포, iOS/Web 빌드, 코어 전용 NUnit 테스트 구성과 시각 품질 검증은 후속 범위다. |

## 2026-12-01 · Step 0.9 Android 실기기 빌드 및 실행

기준 커밋 `ebef68b`에서 로컬과 원격 `main`의 일치를 확인하고, 기존 `Assets/Scenes/SampleScene.unity` 한 개로 Android 개발 파이프라인을 검증했다(DEC-01).

| 항목 | 실측 결과 |
| --- | --- |
| 기기·도구 | SM-S931N, Android 17(API 37), arm64-v8a, 1080 × 2340. ADB 37.0.1에서 승인된 기기로 인식했다. Unity 6000.6.11f1, URP 17.6.0, Build Tools 36.0.0, NDK r27c, OpenJDK 17.0.21을 사용했다. |
| 빌드 설정 | 앱 이름 `Golf Strategy Lab`, Android 개발 ID `com.golfstrategylab.dev`, ARM64 단일 ABI, IL2CPP. Unity `BuildPipeline.BuildPlayer`에 `BuildOptions.Development`를 지정해 APK를 생성했다. 산출물의 minSdk는 26, targetSdk는 36이다. 출시용 ID와 지원 OS 정책은 미정이다. |
| 빌드 결과 | Unity BuildReport 기준 성공, 288.8초, 오류 0건·경고 0건. 성공 회차의 Editor 실행부터 종료까지는 298.8초였다. APK 실파일은 39,962,947바이트(38.11 MiB), SHA-256은 `a3d88c9a3898ee69b28c0715da8cb7880d0078371f44725bccd36a1d6ec062e3`이다. |
| APK 검사·설치 | 서명 검증을 통과했다. APK에서 앱 이름, 패키지 ID, 디버그 가능 플래그, arm64-v8a 및 libil2cpp.so를 확인했다. 대상 ID의 기존 앱·잔존 패키지 기록이 없는 현재 사용자에 ADB로 신규 설치했다. |
| 실행·렌더링 | UnityPlayerGameActivity 콜드 실행 성공. Android가 보고한 Activity 시작 시간은 258ms다. 앱의 전경 포커스와 Adreno 830의 Vulkan 초기화를 확인했다. 실기기 캡처에서 기본 Scene의 푸른 하늘, 지평선, 하단의 Development Build 표시를 확인했다. |
| 오류·경고 | 첫 시도는 임시 스크립트의 `GetSteps()` 호출로 컴파일 오류가 발생했다. 설치된 Editor의 `BuildReport.steps`로 수정하고 재빌드했다. 성공 회차의 Editor 로그에는 라이선싱 진단 및 렌더 파이프라인 패키지의 partial class 관련 메시지가 있었다. 기기에서는 `AssetPackManager`를 찾지 못한 `ClassNotFoundException`이 Unity 오류로 1회 기록됐다. 실행 86초 시점에 앱은 살아 있었고 해당 앱의 치명적 오류·크래시·ANR 기록은 발견되지 않았다. |
| 판정·범위 | 단일 기기에서 개발 APK 빌드·설치·실행·렌더링 통과. 출시 빌드, 다른 OS·기기 호환성, 장시간 안정성, 성능, Play Asset Delivery, iOS와 Web은 미검증이다. 임시 빌드 스크립트와 .meta는 제거했다. APK·로그·화면 캡처는 저장소 밖에 보관했다. |

## 2026-12-01 · Step 0.10 Simulation Core 기반과 v0.0 검증

### Android 시작 예외 조사

기기에 설치된 Step 0.9 APK의 SHA-256이 당시 산출물과 일치했다. 기존 앱 로그에는 `AssetPackManager`를 찾지 못한 예외 메시지만 있고 Java 프레임은 없었다. 같은 APK의 콜드 실행에서 Java 디버거를 사용해, 부모 클래스 로더의 탐색과 실제 DEX 검색 실패를 구분했다. 아래는 기존 로그와 메시지가 일치하는 `ClassNotFoundException`을 던진 시점의 Java 프레임 전체다(위에서부터 예외 발생 위치).

```text
dalvik.system.BaseDexClassLoader.findClass:253
java.lang.ClassLoader.loadClass:644
java.lang.ClassLoader.loadClass:580
java.lang.Class.classForName [native]
java.lang.Class.forName:591
```

- **패키징 근거.** Step 0.9 APK의 모든 DEX(4개)에 `com.google.android.play.core.assetpacks.AssetPackManager` 정의가 없다. Gradle에는 launcher·unityLibrary만 포함됐고 PAD 의존성이나 에셋 팩 모듈이 없었다. Split Application Binary는 꺼져 있다. Unity 6.6은 에셋 팩이 있는 프로젝트에서 PlayCore 의존성을 추가한다고 설명한다. [Unity 6.6 런타임 에셋 팩 문서](https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/android/developing/application-size-restrictions/play-asset-delivery/asset-packs-manage)
- **발생 위치와 한계.** 기존 개발 APK를 다시 시작하면 APK 마운트 후, `InitializeScriptEngine OK` 전에 Unity가 오류를 한 번 기록하고 Vulkan 초기화를 계속한다. 프로젝트 코드에는 PAD 호출이 없다. 설치된 Unity Player의 네이티브 심볼에는 `AndroidAssetPacks::InitManager`가 있다. 관측 순서는 Player 초기화 중의 클래스 탐색과 일치한다. 기기는 네이티브 백트레이스 요청에 root 권한이 필요하다고 응답했다. 실제 네이티브 호출 함수·분기는 확정할 수 없었다.
- **공식 자료 대조.** 6000.6.11f1 릴리스 노트와 Issue Tracker에서 이번 스택과 조건이 일치하는 공개 수정 항목을 확인하지 못했다. 관련 사례 UUM-10802는 이미 포함된 Play Core에서 메서드를 찾지 못해 크래시가 발생한 사례다. 이번 APK에서는 해당 클래스 정의 자체가 없다. [6000.6.11f1 릴리스 노트](https://unity.com/releases/editor/whats-new/6000.6.11f1) · [UUM-10802](https://issuetracker.unity.com/issues/16568/crash-when-using-unity-built-in-play-asset-delivery-integration-together-with-play-core-libraries-200)

### 코어·Android 최종 검증

| 확인 항목 | 결과와 근거 |
| --- | --- |
| 소스와 의존성 | MSBuild의 컴파일 입력과 Unity 컴파일러 응답 파일이 같은 코어 원본과 테스트 원본을 가리켰다. No Engine References를 사용하며 두 코어 DLL의 메타데이터에서 참조 어셈블리는 각각 `netstandard` 하나였다. |
| 독립 실행 | 루트 SDK `10.0.404`. `netstandard2.1` Release 빌드 성공(경고·오류 0). `net10.0`에서 NUnit 4.6.1 테스트 4개를 모두 통과했다. |
| Unity EditMode | Unity Test Framework 1.8.0에서 같은 4개 테스트 통과, 건너뜀 0. 두 실행기에서 상쇄·32비트 상한 초과·하한 미만의 합이 각각 0, 2147483648, -2147483649였고 Unity 어셈블리 참조 부재 검사도 통과했다. |
| Android 빌드 | 소스·에셋·패키지·설정 84개 파일을 저장소와 해시 대조한 별도 빌드 디렉터리를 사용했다. 첫 회귀 빌드에서 UAC0009를 발견해 검증 코드의 개발 빌드 판별을 `Debug.isDebugBuild`로 바꿨다. 최종 ARM64 IL2CPP Development APK 빌드 성공(캐시 사용 49.8초, 오류·경고 0, 39,964,167바이트). APK SHA-256은 `4df41b2a9b5dfb18b09ccdfb5e7a9a18035a061caa202e29879546654c015dbb`다. |
| 업데이트·실행 | SM-S931N(Android 17, API 37)에 기존 서명과 동일한 `com.golfstrategylab.dev`를 `adb install -r`로 업데이트했다. Step 0.9 최초 설치 시각이 유지됐으며 설치된 APK 해시가 최종 산출물과 일치했다. 콜드 실행한 IL2CPP 프로세스에서 `GSL_CORE_PROBE PASS 2147483647 + 1 = 2147483648`을 확인했다. |
| 렌더링·런타임 | Adreno 830에서 Vulkan 초기화를 확인했다. 전경 SampleScene의 하늘·지평선·Development Build 표시가 렌더링됐고 1080 × 2340 PNG가 Step 0.9 캡처와 바이트 단위로 일치했다. 최종 콜드 실행 후 1분 55초 시점에 같은 프로세스가 유지됐다. 클래스 조회 오류 1회, 추가 Unity 오류·치명적 신호·앱 종료 이력의 크래시·ANR은 0건이었다. |
| 범위·판정 | v0.0 완료. DEC-01은 독립 빌드·테스트와 Android 개발 기기 경로까지 확정했다. GSL-Q01은 코어 경계·동일 입력 결과·IL2CPP 호출까지 검증했다. 물리·확률·스코어 모델과 코어 결과 시각화는 후속 구현 대상이다. iOS·Web, 출시 빌드와 장시간 안정성은 미검증이다. |

**남은 오류와 후속 확인.** 직접 설치한 단일 APK에서 예외 이후에도 코어 실행과 렌더링이 확인돼 v0.0 완료 기준을 충족했다. PAD 라이브러리 추가나 로그 필터 변경은 적용하지 않았다. 다음 Editor 호환성 검토 때 동일한 APK 조건으로 콜드 실행을 반복하고, 처음으로 AAB/PAD를 도입할 때는 실제 에셋 팩 다운로드·로드를 별도로 검증한다. 오류가 Scene 로드 실패나 크래시를 동반하면 해당 플랫폼 검증을 보류하고 최소 재현 프로젝트와 스택으로 Unity 이슈를 재검토한다.

재실행 명령과 기기 로그의 기대값은 [README](../README.md)에 있다. APK, 테스트 결과, 스택, 앱 로그와 화면 캡처는 저장소 밖에 보관했다.

## 2026-12-01 · v0.1 Step 1.2 좌표계와 지형 모델

출발점에서 홀까지 +Z 방향으로 20 m인 L0 시험 지형을 Pure C# 코어에 구현했다. `FlatTestTerrain`이 미터 단위의 `double` 좌표, 닫힌 지형·페어웨이 경계, 타원형 그린과 지면 높이를 제공한다. `Sample(x, z)`는 표면과 높이를 함께 반환하고, 영역 밖 또는 비유한 입력에서는 `null`을 반환한다. 수식과 경계 예시는 [아키텍처](ARCHITECTURE.md)에 기록했다.

| 검증 | 결과 |
| --- | --- |
| 독립 .NET | SDK 10.0.404에서 `netstandard2.1` Release 빌드 성공(경고·오류 0). `net10.0` NUnit 42/42 통과. |
| Unity EditMode | Editor 6000.6.11f1에서 42/42 통과. 두 실행기의 전체 테스트 이름을 대조해 같은 지형 38개·기존 CoreProbe 4개가 실행됐고 건너뜀이 없음을 확인했다. |
| 소스·의존성 | 독립 테스트 프로젝트에 `FlatTestTerrainTests.cs`를 등록했다. MSBuild 입력과 Unity 컴파일러 응답 파일이 같은 지형·테스트 원본을 가리켰고, 양쪽 코어 DLL의 참조 어셈블리는 각각 `netstandard` 하나였다(GSL-Q01). |
| 경계 사례 | 출발점·홀 좌표와 수평 거리, 전체 네 변·네 꼭짓점과 외부, 타원의 축 끝·사선 경계, 겹친 표면의 우선순위, 세 표면의 높이 0 m, 두 축 각각의 NaN·±Infinity를 확인했다. 사선 경계 (8, 24.8)과 그 바로 다음 `double` Z도 구분했다. |
| 별도 격자 대조 | X = −16…16 m, Z = −6…36 m의 0.25 m 격자에서 코어 DLL 출력을 정수식 기준과 비교했다. 그린 4,009점, 페어웨이 3,466점, 러프 12,006점, 외부 2,320점으로 총 21,801점이 모두 일치했다. |

검증 범위는 계산 모델과 두 테스트 실행기까지다. Unity Mesh·Scene 시각화, 물리 엔진 연동 및 이 지형 모델의 실기기 실행은 미검증이다. v0.1의 3D 환경·카메라 완료 기준(GSL-F03)은 후속 작업으로 남는다.

## 2026-12-01 · v0.1 Step 1.3 지형 Mesh와 Scene 렌더링

기준 커밋 `b089ff5`의 `FlatTestTerrain`을 입력으로 사용했다. [ShortGameTest](../Assets/GolfStrategyLab/Scenes/ShortGameTest.unity)를 열면 편집 모드에서도 Mesh가 생성된다. Scene에는 지형, Directional Light, 검사용 직교 카메라를 배치했다. 기존 SampleScene과 빌드 목록은 유지했다.

| SubMesh | 삼각형 | XZ 면적 |
| --- | ---: | ---: |
| Green | 8,056 | 251.75 m² |
| Fairway | 6,720 | 210.00 m² |
| Rough | 23,624 | 738.25 m² |
| 합계 | 38,400 | 1,200.00 m² |

- **기하 검증.** 공유 정점 19,481개 전체의 격자 좌표·코어 높이·법선·UV·Bounds를 대조했다. 모든 인덱스가 유효하고 셀마다 서로 보완되는 위쪽 삼각형이 정확히 두 개였다. 중복·퇴화·빈 셀이 없었고 세 SubMesh의 모든 중심점 분류가 코어와 일치했다.
- **테스트와 수명주기.** 독립 NUnit 42/42, Unity EditMode 50/50 통과(공통 42개 + Presentation 전용 8개). 편집 모드에서 연속 재생성 3회, 비활성화·재활성화, 오브젝트 삭제 시 Mesh 참조와 기존 인스턴스 해제를 확인했다. 독립 테스트 프로젝트에는 기존 공통 테스트 소스 두 개만 포함된다.
- **렌더링.** Windows Editor 6000.6.11f1에서 D3D11과 URP 17.6.0으로 실제 Scene 카메라를 렌더링했다. 720 × 1560 및 1280 × 720에서 네 모서리의 가시성을 확인했고, 720 × 1280 캡처에서는 세 표면과 배경을 픽셀로 구별했다. 새 Library로 임포트한 직후 첫 오프스크린 프레임이 그린색 하나로 그려지는 현상을 재현했다. 엔진 내부 원인은 미확정이다. 최종 검사는 셰이더를 동기 컴파일하고 초기화 프레임을 한 번 그린 다음 Editor 업데이트 후 다음 프레임을 판독한다. 작업 저장소와 새로 임포트한 복사본 모두 50/50이었고 두 PNG의 SHA-256도 일치했다. [전체 지형 캡처](evidence/step-1.3-terrain.png)
- **경계 오차.** 모델의 그린 면적은 80π ≈ 251.3274 m², 표시 면적은 251.75 m²로 순차이는 +0.4226 m²다. 경계 셀을 128 × 128 등분해 비교하면 과대 표시 약 1.48 m²와 누락 약 1.06 m²가 함께 존재한다. 표면이 다르게 표시될 수 있는 지점은 이론상 계산 경계에서 최대 `0.25 × √5 / 3 ≈ 0.1864 m` 이내다(삼각형 중심에서 가장 먼 정점까지의 거리). 페어웨이 직선 변은 격자선과 일치한다.
- **비용과 범위.** 생성 1회에 정점·중심점 합계 57,881번 코어를 조회하고 법선과 Bounds를 계산한다. 프레임마다 Mesh를 갱신하는 경로는 없다. 같은 면적에서 간격을 절반으로 줄이면 삼각형 수는 4배가 되며 현 16비트 인덱스의 정점 범위를 넘는다. 이번 단계는 Editor 검증까지이며 Android 빌드·실기기 프레임 시간과 메모리 측정은 후속 범위다.

재실행하려면 그래픽 장치가 활성화된 Unity EditMode Test Runner에서 `GolfStrategyLab.Simulation.Core.Tests`와 `GolfStrategyLab.Presentation.Tests`를 실행한다. Editor 실행 전에 환경 변수 `GSL_TERRAIN_CAPTURE`에 쓰기 가능한 PNG 경로를 지정하면 세로 렌더 검사 중 캡처를 저장한다.

## 2026-12-01 · v0.1 Step 1.4 공·홀·깃대와 위치 마커

기준 커밋 `96a3e0a`의 ShortGameTest에 `Golf Landmarks` 루트를 추가했다. 공과 홀은 [코어 규격과 지형 기준점](ARCHITECTURE.md)을 사용한다. 별도 원형·마름모형 Mesh의 크기를 바꿔도 실제 장비의 위치·치수와 코어 데이터는 유지된다.

| 검사 | 확인 결과 |
| --- | --- |
| 실제 장비 | 공 Mesh는 세 축 모두 지름 0.04267 m, 중심 (0, 0.021335, 0), 최하단 Y = 0이다. 홀 원판의 X·Z 지름은 각각 0.108 m, 중심은 (0, 0.0025, 20), 윗면은 Y = 0.003 m다. 지면 기준으로 출발점에서 홀까지 20 m다. |
| 깃대·깃발 | 지름 0.018 m인 깃대는 홀의 지면부터 Y = 1.8 m까지 선다. 붉은 깃발의 중심은 (0.225, 1.65, 20), 크기는 X·Y·Z 순서로 0.45 × 0.30 × 0.012 m다. 모두 L0 표시값이다. 장비·마커 계층에 Collider와 Rigidbody는 0개다. |
| 치수 오류 수정 | 첫 검사에서 홀 지름이 0.216 m로 측정됐다. 설치된 Editor에서 구형 `Cylinder.fbx`의 실제 정점 폭이 2임을 확인했다. 홀·깃대 Mesh 참조를 정점 크기 1 × 2 × 1인 `New-Cylinder.fbx`로 교체한 뒤 실제 월드 치수로 재검증했다. |
| 코어·Scene 회귀 | SDK 10.0.404의 독립 NUnit **46/46**, Unity Editor 6000.6.11f1 EditMode **60/60** 통과, 건너뜀 0. 기존 42개 공통 테스트와 8개 Presentation 테스트를 포함한다. 두 코어 DLL의 참조 어셈블리는 각각 `netstandard` 하나다. 기존 지형의 정점 19,481개, 삼각형 38,400개, 면적 1,200 m²와 표면 분류 검사가 통과했다. |
| 마커 실측 | 공·홀 위치에서 보조 마커만 끈 비교 프레임과 픽셀 차이를 측정했다. 공/홀 순으로 720 × 1280에서 **18 × 18 / 18 × 17 px**, 1280 × 720에서 **14 × 14 / 14 × 13 px**였다. 외곽 폭을 1.5배로 바꾸는 검사에서 실제 공과 홀의 월드 Bounds는 동일했다. |
| 렌더 회귀 | 기존 지면 표본을 공·홀에서 떨어진 내부점으로 옮겼다. 기존 Library의 첫 상공 프레임은 지면 세 색과 배경이 구별됐다. 새 Library의 첫 오프스크린 요청에서는 세 지면 표본이 모두 흰색으로 읽혀 Step 1.3의 초기화 현상이 재현됐다. 다음 프레임은 정상이며 세로·가로·홀 사선 PNG는 두 환경에서 각각 바이트 단위로 일치했다. 엔진 내부 원인은 미확정이다. |

실제 Scene의 모든 장비·마커가 보이는 캡처다. 사선 두 장은 테스트가 연 Scene에서만 카메라를 잠시 재배치해 촬영했다. [세로 상공](evidence/step-1.4-overhead.png) · [가로 상공](evidence/step-1.4-wide.png) · [출발점 쪽 사선](evidence/step-1.4-ball.png) · [홀 쪽 사선](evidence/step-1.4-oblique.png)

재실행 시 Presentation EditMode 테스트의 PNG 출력 환경 변수는 각각 `GSL_TERRAIN_CAPTURE`, `GSL_EQUIPMENT_LANDSCAPE_CAPTURE`, `GSL_EQUIPMENT_BALL_CAPTURE`, `GSL_EQUIPMENT_OBLIQUE_CAPTURE`다. 검증 범위는 Windows Editor에서의 정적 배치와 URP 렌더링이다. 공 운동·충돌·홀아웃·측정 성능은 미검증이며 Android 빌드는 Step 1.7 범위다.

## 2026-12-07 · v0.1 Step 1.5 학습 시점 전환

`4ca03b7`에서 시작했다. ShortGameTest의 카메라 하나에서 Overview → Player → Side를 즉시 전환한다. 초기 화면은 Overview다. 코어 지형·장비·기존 Mesh·SampleScene·Android 빌드 설정은 기준 커밋과 같다. [카메라와 UI 구조](ARCHITECTURE.md)

| 화면 / 캡처 | Overview | Player | Side |
| --- | --- | --- | --- |
| 720 × 1280 | [상공](evidence/step-1.5/overview-720x1280.png) | [골퍼](evidence/step-1.5/player-720x1280.png) | [측면](evidence/step-1.5/side-720x1280.png) |
| 1080 × 2340 | [상공](evidence/step-1.5/overview-1080x2340.png) | [골퍼](evidence/step-1.5/player-1080x2340.png) | [측면](evidence/step-1.5/side-1080x2340.png) |
| 1280 × 720 | [상공](evidence/step-1.5/overview-1280x720.png) | [골퍼](evidence/step-1.5/player-1280x720.png) | [측면](evidence/step-1.5/side-1280x720.png) |

- **구도.** 위 표의 해상도 순으로 Overview의 직교 반높이는 28.000 / 34.125 / 23.625 m, Side는 22.400 / 27.300 / 7.088 m였다. Side에서 +Z가 화면 오른쪽이며, 두 장비 사이의 지면 위 공간을 볼 수 있다. Player는 (0, 1.6, −3) m에서 수직 FOV 50°, 하향 16.03°다.
- **마커 판독.** 마커 또는 가까운 실제 공만 숨긴 비교 프레임과의 픽셀 차이로 가시 폭을 측정했다. 짧은 변 720 px에서 표시된 보조 마커는 19–20 px, 1080 px에서는 29–30 px였다. Player 세로 화면의 실제 공은 18 / 32 px여서 원형 마커가 숨겨졌다. Player 가로에서는 원형 마커가 20 px였다. 홀 마름모는 아홉 조합 모두 식별됐다.
- **입력.** Play Mode에서 가상 장치의 누름·해제 이벤트를 Queuing하고 실제 InputSystemUIInputModule과 GraphicRaycaster를 통해 Overview → Player(마우스) → Side(터치) → Overview(마우스) 전환을 확인했다. 선택 버튼 배경·밑줄, 12회 반복 전환 시 Camera·버튼 인스턴스 유지, 합성 Safe Area의 앵커·상단 여백도 검사했다.
- **회귀.** 독립 NUnit 46/46, Unity 테스트 72/72(기존 60개, 신규 12개). 렌더 검사에서 아홉 조합 모두 UI와 공·홀이 확인됐다. 카메라 뒤·화면 밖 마커 숨김, 실제 장비 Bounds 보존, 기존 지형 면적·표면 분류도 통과했다.
- **첫 프레임.** 기존 Library에서는 최초 상공 요청부터 세 지면과 배경이 구별됐다. 새 Library에서 상공 검사를 단독 실행하자 최초 요청의 지면 표본 세 개가 모두 흰색이었고 다음 프레임은 정상으로 돌아왔다. 최종 소스를 새로 임포트한 전체 실행도 72/72 통과했고, 안정화된 아홉 PNG가 작업 저장소의 결과와 각각 바이트 단위로 일치했다. 현상의 엔진 내부 원인은 미확정이다.

재실행은 그래픽 장치를 사용하는 Windows Editor의 Test Runner에서 두 테스트 어셈블리를 선택한다. 개별 PNG는 Editor 실행 전 `GSL_CAMERA_<프리셋>_<화면너비>`를 쓰기 가능한 PNG 경로로 지정하면 저장된다(예: `GSL_CAMERA_Player_720`). 이번 검증은 Editor의 가상 포인터·렌더 타깃 기준이며 실제 모바일 터치, 기기 노치와 성능은 Step 1.7에서 확인할 범위다.

## 2026-12-07 · v0.1 Step 1.6 공유 지형과 공 중심 전달

기준 커밋 `8e910a5`에서는 TerrainMeshView가 재생성 시, GolfLandmarksView가 장비 배치 시, ShortGameCamera가 생성 시 각각 지형을 만들었다. 이제 세 컴포넌트는 ShortGameTest의 Terrain 오브젝트에 있는 `ShortGameSceneContext`를 명시적으로 참조한다. 공의 현재 중심을 전달하는 API와 사용 단위는 [아키텍처](ARCHITECTURE.md)에 기록했다.

| 검증 항목 | 실측 결과 |
| --- | --- |
| 소유권·오류 처리 | 세 소비 컴포넌트에서 동일 객체 참조를 확인했다. 동시에 연 두 Scene은 서로 다른 지형을 소유했다. 미지정 참조와 다른 Scene의 Context는 오류로 거부됐다. |
| 좌표 전달 | 페어웨이 (1.23456789123, 0.021335, 4), 그린 (1, 0.021335, 22), 공중 (2.25, 3.1470139123, 9) m의 중심을 전달했다. 마지막 좌표는 페어웨이 지면에서 공 최하단이 3.1256789123 m 위인 사례다. 모두 **연동 검사용 합성 좌표**다. 원래 double 값, Unity float 위치 및 마커 변위를 대조했다. |
| 갱신·복원 | 위치만 변경했을 때 카메라 행렬·선택과 기존 Mesh 인스턴스가 유지됐다. 세 시점 전환 후 계산 좌표와 실제 공·홀 치수가 유지됐고, 명시적 초기화로 중심 (0, 0.021335, 0)이 복원됐다. 컴포넌트 재활성화는 전달된 중심을 보존하고 Scene 재로드는 새 모델로 시작했다. Edit Mode와 Play Mode 양쪽에서 확인했다. |
| 테스트 | 독립 NUnit **46/46**, Unity **80/80** 통과(기존 72개와 신규 8개, 건너뜀 0). 코어 소스·규격·판정식과 .NET 프로젝트는 이전과 같고 양쪽 코어 DLL이 참조한 어셈블리는 각각 `netstandard` 하나였다. |
| 화면·입력 | 720 × 1280, 1080 × 2340, 1280 × 720 각각의 Overview·Player·Side PNG를 [Step 1.5 기준 캡처](evidence/step-1.5)와 비교해 작업 저장소와 새 Library 양쪽 모두 9개 PNG의 SHA-256 일치를 확인했다. 마우스·터치를 모사한 버튼 왕복 전환 검사도 통과했다. |

검증은 정적 좌표를 전달하는 경로까지다. v0.2의 물리 입력·결과 형식, 연속 샷 계산과 모바일 실기기 성능은 미검증이다. 새 Library의 첫 오프스크린 요청에서 지면 세 표본이 모두 흰색이 되는 기존 현상이 재현됐고 다음 프레임은 정상이었다. 엔진 내부 원인은 미확정이다. Android 빌드와 Step 1.7은 별도 작업으로 남는다.

## 2026-12-07 · v0.1 Step 1.7 Android 실기기 검증

기준 커밋 `fc3c38c`. ShortGameTest를 활성 빌드 목록의 첫 Scene으로 지정했다. Unity 6000.6.11f1, URP 17.6.0, .NET SDK 10.0.404, Build Tools 36.0.0, NDK r27c, OpenJDK 17.0.21, ADB 37.0.1을 사용했다. USB로 승인된 기기는 SM-S931N, Android 17(API 37), arm64-v8a, 물리 해상도 1080 × 2340이다.

### 빌드·업데이트·실행

- **최종 APK.** Golf Strategy Lab, `com.golfstrategylab.dev`, ARM64/IL2CPP Development APK. Unity BuildReport에서 캐시 사용 38.6초, 오류 0·경고 0. 파일은 54,269,047바이트(51.75 MiB), SHA-256 `dc8bf86b7aeaa4ff1ac76892c64e99567fd87f482f75b04eff35860a7181109d`다. Editor 로그에는 기존 라이선싱 진단이 있었고 빌드는 정상 종료했다.
- **설치 경로.** Step 0.10 설치본의 해시와 서명을 확인했다. 예비 APK(269.4초)에서는 가로 회전 직후 Canvas 배치가 끝나기 전에 진단 코드가 읽은 좌표로 탭이 빗나갔다. 진단 판독을 0.5초 늦추고 선택 표시·마커 복원 검사를 추가했다. 최종 APK는 기존 서명과 같고 v2 서명 검증을 통과했다. `adb install -r` 업데이트 후 설치본 해시가 산출물과 같고 최초 설치 시각이 보존됐다. 아래는 최종 APK에서 다시 얻은 결과다.
- **코어 연동.** 3회 모두 첫 Scene은 build index 0의 ShortGameTest, 초기 프리셋은 Overview였다. 기존 CoreProbe가 2147483648을 출력했다. 세 소비자가 같은 지형 객체를 참조하고, 합성 공 중심 (2, 1.25, 9) m를 전달했을 때 실제 공과 마커가 이동했다. 초기 중심과 마커를 복원했고 지형 Mesh 참조·카메라 프리셋도 유지됐다. 합성 좌표는 연동 검사 전용이다. 같은 최종 APK를 진단 플래그 없이 실행해 기본 CoreProbe 1회, 선택 진단 로그 0건과 동일한 안정 Overview PNG를 확인했다.
- **회귀.** 독립 NUnit 46/46, Unity 80/80 통과, 건너뜀 0. SampleScene 에셋, 기존 SDK·URP 설정, 장비 규격과 지형 모델은 기준 커밋과 같다. APK·전체 앱 로그·시작 영상·원시 측정값은 저장소 밖에 보관했다.

### 카메라·터치·화면

| 실제 기기 캡처 | Overview | Player | Side |
| --- | --- | --- | --- |
| 세로 1080 × 2340 | [상공](evidence/step-1.7/portrait-overview.png) | [골퍼](evidence/step-1.7/portrait-player.png) | [측면](evidence/step-1.7/portrait-side.png) |
| 가로 2340 × 1080 | [상공](evidence/step-1.7/landscape-overview.png) | [골퍼](evidence/step-1.7/landscape-player.png) | [측면](evidence/step-1.7/landscape-side.png) |

그린·페어웨이·러프, 공·홀 마커, Player 시점의 실제 공과 깃발을 화면에서 확인했다. 세로와 가로 모두 Overview → Player → Side → Overview를 ADB 터치로 전환했다. 추가 세로 7회 왕복(21회 전환)에서 매번 선택 버튼 픽셀이 일치했고, 각 화면의 지형·배경 표본 432/432개가 해당 프리셋 기준과 일치했다. 전환 때마다 공·홀 Bounds, 계산용 중심과 지형 Mesh 참조를 점검했다.

Unity 좌하단 기준 Safe Area는 세로 (0, 0, 1080, 2237), 가로 (103, 0, 2237, 1080)이다. 실제 버튼 중심은 ADB 좌상단 좌표계에서 세로 (345/540/735, 163), 가로 (1027/1222/1417, 60)로 안전 영역 안에 있었다. 회전 검사 후 기존 세로 잠금 설정을 복원했다. Player에서 홈으로 이동한 뒤 3초 후 같은 PID로 복귀했고, Side·Overview 입력이 동작했다. 복귀 후 Overview PNG는 복귀 전과 동일했다. 손가락 직접 조작과 주관적 조작감은 미확인이다.

<a id="android-performance-v01"></a>

### 성능 기준선

진단을 켠 개발 플레이어에서 시점·방향 변경 후 3초를 제외하고 연속 Unity LateUpdate 간격을 **행마다 300개** 측정했다. 평균 FPS는 프레임 수/총 경과 시간, P95는 nearest rank다. FrameTimingManager의 유효 CPU·GPU 표본도 각 300개다. CPU 프레임 시간에는 대기가 포함될 수 있다. PSS는 각 구간 직후 대상 PID의 `dumpsys meminfo`에서 얻었다.

| 방향·시점 | 구간(s) | 평균 FPS | 프레임 중앙값(ms) | P95(ms) | CPU 중앙값(ms) | GPU 중앙값(ms) | 앱 PSS(MiB) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 세로 Overview | 9.998 | 30.01 | 33.325 | 33.997 | 33.322 | 2.742 | 303.44 |
| 세로 Player | 9.997 | 30.01 | 33.331 | 33.988 | 33.325 | 2.528 | 312.55 |
| 세로 Side | 9.997 | 30.01 | 33.310 | 34.007 | 33.316 | 1.462 | 311.70 |
| 가로 Overview | 9.997 | 30.01 | 33.331 | 33.993 | 33.317 | 1.949 | 315.95 |
| 가로 Player | 9.997 | 30.01 | 33.319 | 33.928 | 33.325 | 2.765 | 316.16 |
| 가로 Side | 9.997 | 30.01 | 33.321 | 33.946 | 33.324 | 2.184 | 316.25 |

측정 중 조회한 디스플레이 모드는 약 60 Hz(기기 보고 지원 모드 10~120 Hz), Unity `targetFrameRate=-1`, USB 충전, 배터리 96%·28.4°C·열 상태 0이었다. 지형 정점 19,481개·삼각형 38,400개. 추가 21회 전환 전후 같은 Overview에서 PSS는 311.80 → 314.99 MiB(+3.19 MiB)였다. Camera 1개·버튼 3개·TerrainMeshView 1개·로드된 Mesh 8개와 지형 Mesh 인스턴스가 유지됐다. 단일 기기의 짧은 개발 빌드 측정이며 장시간 메모리 증가, 열 스로틀링, 출시 빌드 성능은 미검증이다. DEC-06의 최종 성능 목표는 미정이다.

### 런타임 오류와 첫 화면

- **AssetPackManager.** 직접 설치한 단일 APK의 콜드 실행 3회에서 클래스 조회 예외가 매번 1회 발생했고 이후 Scene·코어·렌더링이 정상 동작했다. 별도 Java 디버거 실행에서 `BaseDexClassLoader.findClass:253 → ClassLoader.loadClass:644 → ClassLoader.loadClass:580 → Class.classForName [native] → Class.forName:591`로 Step 0.10의 5개 프레임과 순서·줄 번호가 일치했다. 진단 플래그 없는 추가 일반 실행에서도 1회였다. 관측한 앱 로그에서 추가 Unity 오류·치명적 신호, 대상 앱 종료 이력에서 크래시·ANR은 발견되지 않았다. PAD 의존성 추가와 로그 억제는 적용하지 않았다.
- **첫 프레임.** 앱의 전경 포커스를 확인한 뒤 각 콜드 실행에서 약 5초간 Android 화면을 녹화하고 초기 스크린샷도 확보했다. 로컬 디코더로 206/210/208개 녹화 프레임에서 그린·페어웨이·러프와 배경 지점의 밝기를 대조했다. 배경이 어두우면서 세 지면 표본이 모두 흰색인 기록 프레임은 0개였다. 세 표면이 구별된 첫 녹화 프레임은 각 121/125/122번이다. 포커스 대기, 인코딩·축소·샘플링으로 실제 패널에 표시된 최초 프레임은 특정할 수 없다. Editor 오프스크린 첫 프레임 현상은 별도 미해결 사항이다.

**Step 1.7 완료.** SM-S931N에서 개발 APK의 설치·실행·화면·터치·코어 연동을 검증하고 성능 기준선을 기록했다. Step 1.8과 v0.2는 착수 전이다.

<a id="v01-baseline"></a>

## 2026-12-07 · Step 1.8 — v0.1 최종 기준선

**판정: v0.1 완료, v0.2 물리 엔진 설계 착수 가능.** 이 판정의 범위는 정적 샷 영역 관찰, 데이터 전달, Android 개발 플레이어까지다. 실제 샷 진행을 포함하는 GSL-F03 전체 인수는 v0.2 이후에 수행한다. [요구사항별 상태](REQUIREMENTS.md) · [단계별 완료 기준](ROADMAP.md)

| 단계 | 구현 및 검증 근거 |
| --- | --- |
| 1.1 좌표계·단위 | +X 오른쪽, +Y 높이, +Z 전방, 1 Unit = 1 m. 미터 단위 double과 출발점–홀 20 m를 검증했다. 별도 1.1 커밋은 없고 1.2에서 함께 구현·검증했다. |
| 1.2 지형 (`b089ff5`) | L0 평지 모델의 닫힌 경계, Green → Fairway → Rough 우선순위와 유효 좌표를 검증했다. 독립 정수식과 지형 21,801점이 일치했다. |
| 1.3 Mesh (`96a3e0a`) | 공유 정점 19,481개, 삼각형 38,400개, 면적 1,200 m². 모든 삼각형 중심이 해당 코어 표면과 일치하고 메모리 해제 경로를 검증했다. |
| 1.4 장비 (`4ca03b7`) | L1 치수와 L0 가독성 표시를 분리했다. 공 중심 (0, 0.021335, 0) m, 홀 지름 0.108 m, 깃대 1.8 m와 독립적인 마커 크기를 검증했다. |
| 1.5 카메라 (`8e910a5`) | 카메라 하나로 세 시점을 전환한다. 해상도 세 종류, 버튼 선택과 장비 가시성을 확인했다. 이번 회귀에서도 9개 PNG가 Step 1.5와 바이트 단위로 일치했다. |
| 1.6 코어 연동 (`fc3c38c`) | Scene Context 한 개의 지형을 세 소비자가 공유한다. 합성 공 중심 전달·복원 시 기존 Mesh와 카메라 구도를 유지한다. 코어 DLL 두 종의 참조는 각각 `netstandard` 하나였다. |
| 1.7 Android (`19a4c1c`) | SM-S931N에서 세로·가로 APK 실행, ADB 입력, 백그라운드 복귀 및 성능 기준선을 확인했다. 1.8에서 기존 설치본을 일반 모드로 콜드 실행하고 가로 Overview → Player → Side → Overview를 재검증했다. 각 전환의 버튼과 화면 표본 1,156/1,156개가 해당 1.7 기준과 일치했다. 손가락 직접 조작은 미검증이다. |

### 최종 회귀와 산출물 식별

- Windows에서 SDK 10.0.404로 `netstandard2.1` Release 빌드(경고·오류 0), 독립 NUnit 46/46, Unity 6000.6.11f1 전체 80/80 통과. 실패·건너뜀 0. 기존 Library의 상공 첫 프레임에서 세 지면과 배경을 구분했다. 일반 Android 실행에서는 CoreProbe PASS 1회, 선택 진단 0건, 알려진 예외 1회, 관찰 구간의 추가 Unity 오류·치명적 신호 0건이었다.
- 빌드 진입점이 절대 경로와 확장자만 검사하던 차이를 수정했다. Editor에서 외부 APK 경로 1개 허용, 미지정·상대·드라이브 상대·다른 확장자·프로젝트 루트/하위·`..` 우회·정션 등 8개 거부를 확인했다. 변경은 빌드 호출 전의 Editor 전용 검사다. 플레이어 코드·패키지·빌드 설정·Scene에 차이가 없어 APK를 다시 만들지 않았다.
- **APK 소스 커밋** `19a4c1c0271817a0a838e891ea5cb9f22eb26c51`. 당시 보존된 빌드 디렉터리에서 추적 대상 159개를 Git blob과 대조했다. 156개가 같고 빌드 후의 Mobile_RPAsset, UniversalRenderPipelineGlobalSettings, GraphicsSettings에 Unity 직렬화 차이가 남았다. 세 파일의 실제 사본도 보관했다. 플레이어 소스·Scene·manifest·lock 및 시작 Scene 목록은 일치한다. 재빌드 바이너리의 비트 일치까지 보증하지 않는다.
- **최종 APK** `GolfStrategyLab-dev.apk`, 54,269,047바이트, SHA-256 `dc8bf86b7aeaa4ff1ac76892c64e99567fd87f482f75b04eff35860a7181109d`. Step 1.7 산출물·장기 보관 사본·현재 설치본이 일치한다. 개인 로컬 보관 경로는 `%USERPROFILE%/Documents/GolfStrategyLab-Baselines/v0.1/19a4c1c/`이다. `build-source/`에는 소스 ZIP과 직렬화 차이 파일, `step-1.7/`과 `step-1.8/`에는 테스트·기기·렌더링 근거가 있다. 원본은 그대로 두었다.
- **근거 목록** `SHA256SUMS.txt`는 60개 파일의 개별 해시를 담고 있으며 목록 자체의 SHA-256은 `aac86996cda17f48c2d175f81986aad3ca178331d20461a208ab0603552470ef`다. **v0.1 개발 기준 커밋**은 이 판정과 출력 경로 검사를 함께 담은 `chore(baseline): close v0.1 verification`이며, 전체 해시는 보관 폴더의 `BASELINE.txt`에서 확인할 수 있다. 주석 태그 `v0.1`은 이 커밋을 식별하기 위한 제안이다.

공개 대상 추적 파일 191개를 검사했다. APK·원시 로그·캐시·임시 산출물 경로, 실제 기기 일련번호와 일반적인 인증 정보·개인 경로 패턴은 발견되지 않았다. 요구사항·결정 ID 22개의 정의와 로드맵 참조, 로컬 링크·앵커 72개를 확인했다.

### 성능 해석

Step 1.7의 [여섯 측정 구간 원표](#android-performance-v01)를 기준으로 보존한다. Development APK, USB 충전, SM-S931N 한 대, 시점·방향별 3초 안정화 후 300프레임씩 약 10초. 평균 30.01 FPS, 프레임 중앙값 33.310–33.331 ms, P95 33.923–34.007 ms, CPU 중앙값 33.316–33.325 ms, GPU 중앙값 1.462–2.765 ms, 앱 PSS 303.44–316.25 MiB다.

이 기기의 Android 품질 설정은 vSyncCount = 0이었고 플레이어는 targetFrameRate = −1을 보고했다. Unity 6.6 문서에서 이 모바일 기본 조합은 전력 절약을 위해 30 FPS를 목표로 한다. 약 60 Hz 디스플레이에서 관측한 30.01 FPS는 이 설정과 일치한다. 60 FPS 유지 능력은 미측정이며 DEC-06은 미정이다. [Unity 6.6 Application.targetFrameRate](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/application/targetframerate)

### 알려진 문제와 완료 차단 판정

| 항목 | 조건·관측 영향 | v0.1 판정과 재검토 시점 |
| --- | --- | --- |
| AssetPackManager 예외 | 단일 APK 직접 설치 후 초기화 중 클래스 조회 실패. 1.7 콜드 3/3회, 이번 일반 실행 1회. 기존 Java 스택 5프레임을 보존했고 Scene·코어·입력 정상. | 비차단. Editor 전환 또는 AAB/PAD 도입 시 재검사한다. 크래시·Scene 실패 동반 시 해당 플랫폼 진행을 보류한다. |
| Editor 첫 오프스크린 지면 | 새 Library 첫 요청에서 지면 표본 흰색, 초기화 다음 프레임 정상. 원인 미확정. | 비차단. 첫 렌더와 안정 프레임 검사를 분리해 유지하고 URP/Editor 변경 때 재현한다. |
| Android 실제 최초 표시 | 기기 녹화 624프레임의 지정 표본에서 흰색 지면 0건. 포커스 대기와 인코딩 구간 이전의 최초 패널 프레임은 확인 불가. | 비차단. 시작 화면 보증이 필요할 때 더 이른 표시 계측 또는 외부 고속 촬영으로 확인한다. |
| 그린 경계 근사 | 0.25 m 격자와 삼각형 중심 분류로 표시 면적 +0.4226 m², 경계 주변 약 0.1864 m 이내에서 표시·계산이 다를 수 있다. | 비차단. 물리·라이에는 코어 Sample을 사용하고 표시 해상도나 경계 요구가 바뀔 때 다시 비교한다. |
| 장시간 성능·메모리 | 개발 빌드의 짧은 관측. 21회 전환 후 PSS +3.19 MiB, 관측 인스턴스 수 동일. 누수·열 안정성 판정 범위 밖이다. | 비차단. 모바일 최적화 및 DEC-06 검토 때 장시간·출시 조건으로 측정한다. |
| 플랫폼·사용성 | SM-S931N 한 대·ADB 터치까지 검증. 다른 Android, iOS·Web 및 사용자 직접 터치·접근성 미검증. | 비차단. 지원 기기 선정·플랫폼 이식·사용자 평가 단계에서 각각 검증한다. |

<a id="step-2-2"></a>

## 2026-12-08 · v0.2 Step 2.2 물리 데이터 구조

v0.1 기준 커밋 `1d693c7`의 코어에 `Vector3d`, `BallState`, `LaunchVelocity.FromAngles`를 추가했다. 상태 생성 시 경과 시간과 세 벡터를 검증하고, 중심 위치·선속도·각속도를 한 시점의 읽기 전용 값으로 보존한다. 지면 출발점에서 중심을 구할 때는 기존 장비 규격을 사용한다. 발사 속도는 SI 단위와 기존 축 방향에 따라 계산한다. [단위와 입력 계약](ARCHITECTURE.md#v02-step-22-운동-상태와-초기-발사-속도)

| 검증 | 결과 |
| --- | --- |
| 독립 Release 빌드 | .NET SDK 10.0.404에서 `netstandard2.1` 코어 빌드 성공. 경고 0, 오류 0. |
| 독립 NUnit | 기존 46개와 신규 40개, 86/86 통과. 실패·건너뜀 0. 첫 실행은 테스트 어댑터의 결과 경로 권한 때문에 중단됐고, 임시 결과 경로를 지정해 전체를 다시 실행했다. |
| Unity 6000.6.11f1 | 공통 코어 86개와 기존 Presentation 34개, 120/120 통과. 실패·건너뜀·미판정 0. 두 실행기에서 동일한 신규 테스트 원본 3개와 기존 코어 DLL의 Unity 참조 부재 검사를 실행했다. |
| 신규 공통 사례 | 벡터 8개, 운동 상태 9개, 발사 변환 23개. 영벡터와 산술, 읽기 전용 값과 중심 좌표, 유한값과 시간 검증, 발사각 경계, 좌우 대칭과 속력 보존을 확인했다. 15 m/s, π/6 rad, 방향 0 rad에서 기대 성분 (0, 7.5, 12.99038105676658) m/s와 절대 오차 10⁻¹² m/s 이내로 일치했다. |

Step 2.2의 검증 범위는 계산 자료형과 초기 속도 변환까지다(GSL-Q01, GSL-F04 기반). 각속도의 회전 방향과 공기역학적 부호, 비행·충돌·구름 모델은 DEC-02의 후속 검토 대상으로 남긴다. 이번 변경의 Android 플레이어 검증은 수행하지 않았다.

<a id="step-2-3"></a>

## 2026-12-08 · v0.2 Step 2.3 중력 기반 포물선과 최초 접촉

기준 커밋 `b552eb2`의 코어에 [중력 해석해](ARCHITECTURE.md#gravity-flight)를 추가했다. 검산용 입력은 중심 (0, 0.021335, 0) m, 속력 15 m/s, 발사각 π/6 rad, 방향 0 rad, 지면 0 m다. 같은 높이로 복귀하는 조건과 sin(π/6) = 1/2을 사용해 구현과 별도로 십진 고정밀 산술로 검산했다. 캐리는 XZ 수평 거리, 상승량은 초기 공 중심 대비 최고점 높이다.

| 항목 | 독립 검산식 (g = 9.81) | 기대값 | .NET·Unity 실행값 | 절대 오차(약) |
| --- | --- | ---: | ---: | ---: |
| 체공 시간 (s) | 15/g | 1.529051987767584098 | 1.5290519877675839 | 2.11 × 10⁻¹⁶ |
| 캐리 (m) | 225√3/(2g) | 19.862967976707308412 | 19.862967976707306 | 2.01 × 10⁻¹⁵ |
| 최대 상승량 (m) | 225/(8g) | 2.866972477064220183 | 2.8669724770642193 | 8.68 × 10⁻¹⁶ |

최초 접촉 중심 Y는 0.021335 m, 접촉 직전 수직 속도는 약 −7.5 m/s였다. 지면에서 수평·하향으로 출발하면 초기 상태 그대로 즉시 접촉하고, 상승 출발하면 하강해 돌아오는 시점을 반환했다. 지면보다 높은 출발점과 빠른 하강에서의 작은 양의 접촉 시간도 검증했다.

| 검증 | 결과 |
| --- | --- |
| .NET SDK 10.0.404 Release | `netstandard2.1` 코어 빌드 성공. 경고 0, 오류 0. |
| 독립 NUnit | 기존 86개 + 신규 공통 23개, 109/109 통과. 실패·건너뜀 0. |
| Unity 6000.6.11f1 | 같은 공통 원본 109개 + 기존 Presentation 34개, 143/143 통과. 실패·건너뜀·미판정 0. |
| 추가 확인 | 시간 0, 누적 시각과 경과 시간, 최고점, 수평 속도·각속도·역학적 에너지 보존, 좌우 대칭, 수직 발사, 정지 상태에서 490.5 m 자유낙하(10 s), 서로 다른 발사·착지 높이, 입력 거부와 오버플로, 반복 재현성, 코어 DLL의 Unity 참조 부재를 확인했다. |

Step 2.3을 완료했다. 일정 중력과 무한 평면은 기준해를 위한 개발 가정(L0)이다. 검산 오차는 이상적 모델 내부의 수치 오차이며 실제 샷의 정확도나 L2·L3 실측 검증을 뜻하지 않는다. 각속도는 보존하며 공기력과 착지 후 거동은 계산 범위 밖이다. Android 플레이어에서 이번 코어 변경은 미검증이다.
