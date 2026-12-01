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
