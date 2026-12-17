# 시뮬레이션 아키텍처

<a id="v02-model"></a>

## v0.2 물리 엔진 개발 기준선

Pure C# 코어가 초기 운동 상태에서 비행 → 순간 충돌·반복 바운스 → 지면 미끄러짐·구름 → 최종 정지를 계산한다. 퍼팅은 지면 상태로 진입한다. Summary와 Trajectory는 같은 물리 계산을 실행하며 Unity는 채택된 결과를 재생한다. 계산면은 균일한 무한 수평면이다. Scene 지형을 전달하면 검사한 경로의 이탈 여부와 사건 위치의 표면을 기록한다. [샷 결과 계약](#single-shot) · [Unity 재생](#shot-playback)

| 적용 위치 | v0.2에서 사용하는 값과 단위 | 코드 출처 |
| --- | --- | --- |
| 비행 중력 | 아래쪽 9.81 m/s² | [GravityFlight](../Assets/GolfStrategyLab/Simulation/Core/GravityFlight.cs) |
| 무풍 공기력 | 밀도 1.225 kg/m³, Cd 0.30, 스핀 양력 비례계수 k 0.60, Cl 상한 0.30 | [AerodynamicParameters.DevelopmentL0](../Assets/GolfStrategyLab/Simulation/Core/AerodynamicParameters.cs) |
| 비행 RK4 | Scene 기준 간격 0.01 s. 마지막 부분 구간과 접촉 정밀화는 별도 처리 | [ShortGameSceneContext](../Assets/GolfStrategyLab/Presentation/ShortGameSceneContext.cs) |
| 순간 충돌·바운스 | 반발계수 0.40, 충돌 마찰계수 0.30, 균질 구 I/(mr²) = 2/5 = 0.40, 종료 수직 속력 ≤ 0.30 m/s, 최대 32회 충돌 | [BounceParameters.DevelopmentL0](../Assets/GolfStrategyLab/Simulation/Core/BounceParameters.cs) · [ImpactModel](../Assets/GolfStrategyLab/Simulation/Core/ImpactModel.cs) |
| 지속 지면 운동 | 미끄러짐 마찰계수 0.25, 구름 유효 감속도 0.60 m/s², 수직축 스핀 각감속도 20 rad/s² | [GroundMotionParameters.DevelopmentL0](../Assets/GolfStrategyLab/Simulation/Core/GroundMotionParameters.cs) |

표의 값과 이상화 조건은 개발 비교용 L0다. 중력 해석해와 독립 수식 검산은 구현의 수치 정확도를 확인한다. 동압·단면적에 따른 항력·양력식, 구름 감속과 접촉 모델 관련 문헌, 장비 대표 규격의 규칙 출처(L1)는 아래 각 모델 절에 있다. 문헌과 규격의 근거는 계수나 샷 전체에 대한 실측 보정·독립 검증 등급으로 승격되지 않는다. DEC-02의 이번 확정 범위와 남은 결정은 [요구사항](REQUIREMENTS.md#v02-acceptance)에 기록한다.

## 경계와 의존 방향

모든 학습 모드는 상황, 라이, 샷 선택과 플레이어 조건을 공통 계산 코어(Pure C# Simulation Core)에 전달한다. 코어는 물리 모델로 한 번의 샷을 계산하고 통계 모델로 반복 시도의 변동을 표현한다. Unity 클라이언트는 입력과 시드 등을 전달하고 결과를 그린다. 코어의 입력·출력에는 Unity 장면, 카메라, 프레임 시간이나 UI 객체가 필요 없어야 한다(GSL-F10, GSL-Q01).

## 코어와 공통 테스트의 소유 위치

| 위치 | 책임과 참조 방향 |
| --- | --- |
| `Assets/GolfStrategyLab/Simulation/Core/` | 코어 C# 원본과 `GolfStrategyLab.Simulation.Core.asmdef`. No Engine References를 켰으며 참조하는 Unity 어셈블리와 사전 컴파일 플러그인은 없다. |
| `dotnet/Simulation.Core/` | SDK 프로젝트가 위 폴더의 C# 원본을 MSBuild `Compile Include`로 직접 컴파일해 `netstandard2.1` 라이브러리를 만든다. Unity도 같은 이름의 어셈블리를 자체 컴파일한다. |
| `Assets/GolfStrategyLab/Tests/EditMode/` | Editor 전용 테스트 어셈블리가 코어를 참조한다. 공통 NUnit 픽스처에서 코어의 계산 결과, 지형 경계와 코어 DLL의 Unity 참조 유무를 검사한다. |
| `dotnet/Simulation.Core.Tests/` | `net10.0` NUnit 실행기는 라이브러리를 `ProjectReference`로 참조하고 같은 테스트 파일을 링크한다. Unity Editor 전용 검사를 추가할 때는 독립 테스트에 포함할 공통 파일만 명시한다. |
| `Assets/GolfStrategyLab/Tests/Android/` | Android Player에서 컴파일하며, `Debug.isDebugBuild`가 참인 경우에만 첫 Scene 로드 직후 코어를 호출하고 실측값을 기기 로그에 출력한다. Unity 생명주기와 로깅 의존성은 이 호출부에 둔다. |

`CoreProbe.Add`는 두 32비트 정수를 64비트 합으로 반환하는 도구 체인 검사용 계산이다. 양수 경계 입력 `2147483647 + 1`의 기대값은 `2147483648`이다. v0.0에서 GSL-Q01 검증은 공통 소스·어셈블리 경계와 호출 경로까지다.

## v0.1 좌표계와 최초 평지 지형

계산 좌표는 `(X, Y, Z)` 순서이며 +X는 오른쪽, +Y는 위, +Z는 출발점에서 바라보는 전방이다. 수평면은 XZ이고 높이는 Y다. 코어는 SI 단위를 사용하며 모든 좌표·반경·높이는 미터 단위의 `double`이다. Unity에서 **1 Unit = 1 m**로 대응한다.

[FlatTestTerrain](../Assets/GolfStrategyLab/Simulation/Core/Terrain/FlatTestTerrain.cs)이 다음 값을 한 곳에서 제공한다. 이 레이아웃의 모든 수치는 개발용 가정값(`EvidenceLevel = "L0"`)이다.

| 항목 | 값 |
| --- | --- |
| 전체 영역 | X ∈ [−15, 15], Z ∈ [−5, 35]. 너비 30 m, 전후 길이 40 m |
| 지면과 기준점 | 전 영역 Y = 0. 출발점 (0, 0, 0), 홀 (0, 0, 20). XZ 수평 거리 20 m |
| 그린 | 중심 (X, Z) = (0, 20), X 반경 10 m, Z 반경 8 m인 타원 |
| 페어웨이 | X ∈ [−6, 6], Z ∈ [−5, 20]인 직사각형 중 그린이 차지하지 않은 부분 |
| 러프 | 전체 영역 안에서 그린과 페어웨이를 제외한 부분 |

`Contains(x, z)`는 전체 직사각형의 네 변과 꼭짓점을 포함한다. `Sample(x, z)`는 안쪽에서 `(Height, Surface)`를 반환한다. 영역 밖이거나 어느 한 축이라도 NaN 또는 ±Infinity이면 각각 `false`와 `null`을 반환한다.

그린은 `((x − cx)/a)² + ((z − cz)/b)² ≤ 1`을 만족하는 닫힌 타원이다. 구현은 주어진 X에서 이 식을 Z 구간으로 푼다. `d = |x − cx|`가 `a`를 넘으면 그린 밖이다. 그 외에는 `h = b × √((a − d)(a + d)) / a`를 구해 `cz − h ≤ z ≤ cz + h`를 검사한다. 경계는 이렇게 산출한 `double` 끝값까지 포함하며 별도의 허용 오차를 더하지 않는다.

표면은 **Green → Fairway → Rough** 순서로 판정한다. 예를 들어 (X, Z) = (6, 13.6)은 타원과 페어웨이 오른쪽 변이 만나는 그린이고, 같은 X에서 Z가 바로 아래로 내려가면 페어웨이다. (8, 24.8)은 그린이며 같은 X에서 그보다 큰 첫 번째 `double` Z는 러프다.

## v0.1 Procedural Mesh와 테스트 Scene

`GolfStrategyLab.Presentation`은 `GolfStrategyLab.Simulation.Core`를 참조한다. [TerrainMeshBuilder](../Assets/GolfStrategyLab/Presentation/TerrainMeshBuilder.cs)는 `FlatTestTerrain.Bounds`에서 X·Z 격자를 만들고 끝 좌표를 모델의 최대 경계에 맞춘다. 격자 간격 0.25 m는 표시 해상도다. 각 정점의 Y는 `Sample(x, z).Height`에서 읽는다. 축 좌표·중심점·표면 조회는 `double`로 처리하고 Unity 정점과 UV를 저장할 때만 `float`로 변환한다.

현재 영역은 120 × 160셀이고 이웃 셀이 정점을 공유한다. 각 셀을 남동–북서 대각선으로 나눠 위에서 보이는 두 삼각형을 만든다. 정점 법선과 Bounds는 완성된 Mesh에서 계산하며 UV는 전체 XZ 영역을 [0, 1]²에 대응시킨다. 삼각형마다 세 정점의 XZ 평균에서 코어의 표면을 조회하고 Green, Fairway, Rough 순서의 SubMesh에 인덱스를 추가한다. 세 URP/Lit Material이 한 겹의 지면을 나눠 그린다.

[TerrainMeshView](../Assets/GolfStrategyLab/Presentation/TerrainMeshView.cs)는 활성화되거나 `Rebuild()`를 호출할 때 Mesh를 만들어 MeshFilter에 연결한다. 교체·비활성화 시 자신이 소유한 Mesh를 해제한다. 편집 모드에서는 즉시, 플레이 모드에서는 Unity의 지연 파괴를 사용한다. Scene에는 Material 참조와 컴포넌트를 저장하고 생성된 Mesh는 저장하지 않는다.

곡선 근처에서는 같은 삼각형 안의 두 지점도 코어에서 서로 다른 표면이 될 수 있다. 화면의 색은 삼각형 중심의 표면을 나타낸다. 샷 위치의 라이와 지면 높이를 판정할 때는 그 지점에서 코어의 `Sample`을 직접 호출한다. Mesh와 Material은 표시 계층에서만 사용한다.

## 공·홀 규격과 위치 표시

[GolfEquipmentSpecs](../Assets/GolfStrategyLab/Simulation/Core/GolfEquipmentSpecs.cs)는 SI 단위의 프로젝트 대표값을 `double`로 관리한다. 특정 제품을 실측한 자료가 없는 초기 장면에서 재현 가능한 한 가지 크기와 질량을 사용하기 위해, 규칙에 적힌 미터법 수치에서 다음 값을 채택했다.

| 항목 | 공식 규칙의 의미 | 프로젝트 대표값 |
| --- | --- | --- |
| 공 지름 | 최소 42.67 mm | 0.04267 m, 반지름은 지름의 절반인 0.021335 m |
| 공 질량 | 최대 45.93 g | 0.04593 kg |
| 홀 지름 | 규정 지름 108 mm | 0.108 m, 반지름 0.054 m |
| 홀 깊이 | 최소 101.6 mm | 0.1016 m |

공의 한계값은 장비 규칙 Part 4의 Weight와 Size, 홀 치수는 Rules of Golf의 Hole 정의에 근거한다. 이 항목의 근거 등급은 문헌 기반 L1이다. 이 등급이 적용되는 범위는 치수와 질량이며, 공의 비행·반발·구름 성능은 미검증이다. [USGA Equipment Rules, Part 4](https://www.usga.org/equipment-standards/equipment-rules-2019/equipment-rules/part-4-rule-4.html) · [USGA Appendix III](https://www.usga.org/etc/designs/usga/content/rule-book/rule-14324.html) · [R&A Equipment Rules, Part 4](https://www.randa.org/en/roe/the-rules-of-equipment/part-4-conformance-of-balls) · [R&A Rules of Golf, Hole](https://www.randa.org/rog/definitions?definitionsEdition=RulesOfGolf)

[GolfLandmarksView](../Assets/GolfStrategyLab/Presentation/GolfLandmarksView.cs)는 코어의 `BallCenter(terrain.Start)`를 읽어 흰 구의 중심을 (0, 0.021335, 0)에 놓는다. 구의 최하단은 출발점의 지면 Y = 0이다. 홀 기준점은 `terrain.Hole`의 (0, 0, 20)이다. 어두운 원판 윗면만 지면보다 3 mm 높여 겹침을 피하고, 지름은 코어 값을 그대로 쓴다. 깊이는 코어의 규격 데이터로 유지한다. 이 원판은 시각 표식이며 지형에 구멍이나 충돌 경계를 만들지 않는다.

깃대는 홀 지면에서 위로 1.8 m, 깃발은 상단에서 +X 방향으로 뻗는다. 깃대 높이·두께, 깃발 치수와 표시 오프셋은 L0 표현값이다. 코어는 카메라, 마커와 uGUI를 참조하지 않는다.

## Step 1.5 카메라와 화면 표시

[ShortGameCamera](../Assets/GolfStrategyLab/Presentation/ShortGameCamera.cs)는 [ShortGameTest](../Assets/GolfStrategyLab/Scenes/ShortGameTest.unity)에 있는 단일 Camera의 위치·회전·투영을 담당한다. 기존 상공 카메라 컴포넌트의 스크립트 GUID를 이어받았다. 선택 또는 화면 크기·Safe Area 변경 시 다시 계산한다. 아래 길이·각도·여백은 학습 구도를 위한 초기 설정이다.

| 프리셋 | 위치와 구도 |
| --- | --- |
| Overview (초기) | 직교 투영. Bounds의 XZ 중앙에서 지형 길이만큼 위에 놓고 수직 아래를 본다. +Z가 화면 위쪽이다. 유효 화면과 종횡비에 맞춰 두 축이 모두 들어가는 최소 반폭에 1.05배 여백을 준다. |
| Player | 원근 투영, 수직 FOV 50°. 출발점에서 홀 반대 방향으로 3 m, 위로 1.6 m. 눈에서 출발점·홀로 향하는 두 단위 방향의 합을 바라봐 가까운 공과 먼 홀을 함께 담는다. 현재 위치는 (0, 1.6, −3), 하향각은 약 16.03°다. |
| Side | 직교 투영. 출발점과 홀의 중점에서 위로 3 m를 기준으로 삼고, 진행 방향 오른쪽으로 지형 폭만큼, 추가로 5 m 위에서 바라본다. +Z가 화면 오른쪽이며 하향각은 약 9.46°다. 수평 반폭은 두 지점 거리의 절반 + 2 m, 세로 반폭은 6 m를 기준으로 가용 영역에 맞춘다. |

두 직교 프리셋은 안전 영역의 상단 버튼 띠를 제외한 공간에 구도를 맞춘다. [CameraPresetControls](../Assets/GolfStrategyLab/Presentation/CameraPresetControls.cs)는 Scene에 저장된 세 uGUI 버튼에서 프리셋 선택을 전달하고, 선택된 버튼의 배경과 밑줄을 바꾼다. Canvas는 같은 카메라의 Screen Space – Camera 모드, 이벤트는 GraphicRaycaster와 InputSystemUIInputModule을 사용한다. 실제 디스플레이에서는 Screen.safeArea를 정규화하고 별도 RenderTexture에서는 대상 전체를 사용한다.

흰 원은 공, 붉은 마름모는 홀이다. 두 외곽 Mesh는 카메라를 향하며 짧은 화면 변이 720 px일 때 폭 20 px, 1080 px일 때 30 px를 목표로 한다. 직교 투영에서는 세로 가시 범위, 원근에서는 각 대상의 카메라 깊이와 수직 FOV로 픽셀당 월드 길이를 구한다. 실제 공의 예상 폭이 목표의 65% 이상이면 공 마커를 숨긴다. 상공에서는 지면 위 5 mm에서 장비를 둘러싸고, 다른 시점에서는 장비 옆·위에 띄운다. 깊이 클립 범위나 뷰포트 밖인 기준점, 가용 영역에 온전히 들어가지 않는 표식은 숨긴다. 표시 계산은 마커 두 개에만 적용된다.

## Step 1.6 Scene 데이터 소유권과 공 중심 전달

[ShortGameSceneContext](../Assets/GolfStrategyLab/Presentation/ShortGameSceneContext.cs)는 ShortGameTest의 Terrain 오브젝트에서 `FlatTestTerrain` 한 개를 소유한다. Mesh·장비·카메라 컴포넌트는 같은 Context에 대한 직렬화된 참조를 받는다. 모델은 Context 인스턴스 초기화 때 준비되므로 소비 컴포넌트 사이의 `Awake` 또는 `OnEnable` 순서를 지정할 필요가 없다. 누락되거나 다른 Scene을 가리키는 참조로 지형에 접근하면 구성 오류가 발생한다. 같은 Scene을 두 번 로드하면 두 Scene은 각각 독립된 모델을 갖는다.

| 담당 | 읽는 값과 수행하는 작업 |
| --- | --- |
| TerrainMeshView | 활성화 또는 명시적 재생성 때 공유 지형을 TerrainMeshBuilder에 전달한다. |
| GolfLandmarksView | 장비 치수와 홀 위치를 표시한다. 마지막으로 전달받은 공 중심을 `double` 튜플로 보관하고 공 Transform을 갱신한다. |
| ShortGameCamera | 공유 지형의 Bounds·Start·Hole로 프리셋을 맞춘다. 공 중심 변경 알림을 받으면 현재 카메라의 투영과 가용 화면 영역으로 마커만 다시 배치한다. |
| SceneCoordinates | 코어와 같은 축·미터 단위를 사용하고, Presentation 경계에서 유한한 좌표를 Unity의 `Vector3`로 변환한다. |

계산 결과를 표시하려면 `GolfLandmarksView.SetBallCenter((x, y, z))`에 **공 중심**을 전달한다. Y에는 반지름을 다시 더하거나 지면 높이를 덮어쓰지 않는다. 호출 후 `CurrentBallCenter`에서 원래의 배정밀도 좌표를 읽을 수 있다. NaN·무한대와 표시 범위를 넘는 값은 기존 위치를 바꾸기 전에 거부한다. 지형·장비 루트는 현재 Scene에서 단위 변환과 회전이 없는 기준 Transform이다.

`Terrain.Start`는 지면 출발점이고 `CurrentBallCenter`는 현재 표시할 중심이다. 최초 배치와 명시적 `ResetBallCenter()`는 `GolfEquipmentSpecs.BallCenter(Terrain.Start)`를 사용한다. 컴포넌트 재활성화는 마지막 중심을 다시 표시하고, Scene 재로드는 새 Context와 초기 중심으로 시작한다. 계산된 위치는 Scene 에셋의 샷 상태로 직렬화하지 않는다. 이 전달 경로는 위치 표시에 한정되며 물리 결과의 형식·계산 시점은 v0.2에서 설계한다.

## Android 실기기 검증 경로

개발 APK는 `EditorBuildSettings`의 활성 Scene 목록을 순서대로 사용한다. 첫 항목은 `ShortGameTest`다. [AndroidDevelopmentBuild.Run](../Assets/GolfStrategyLab/Editor/AndroidDevelopmentBuild.cs)은 시작 Scene, 앱 이름·ID, ARM64와 IL2CPP를 확인하고 Development 옵션으로 APK를 만든다. Editor 실행기는 APK 출력 절대 경로를 정규화한 뒤 프로젝트 내부 및 링크·정션을 거치는 경로를 거부한다. 허용된 경로는 BuildPlayer에 그대로 전달한다. 출력 경로와 재실행 명령은 [README](../README.md)에 있다.

[AndroidDeviceCheck](../Assets/GolfStrategyLab/Tests/Android/AndroidDeviceCheck.cs)는 Android Development Build에서 ShortGameTest를 `--ez gslVerify true`로 콜드 실행한 경우에만 붙는다. CoreProbe와 수치·비용 검사는 같은 플래그 안에서 실행한다. Scene의 컨트롤러·공·시각·선택 상태는 읽기 전용이다. 비용 측정에는 같은 Scene의 Simulator로 별도 결과를 계산하고 재생 컨트롤러에 전달하지 않는다.

Ready·OutsideTerrain·Failed는 결과가 비어 있고 공이 선택 프리셋의 출발점(퍼트 Z=15 m)에 있는지 확인한다. Playing·Paused는 Initial.Time + Elapsed 시각의 코어 중심, Finished는 FinalStop을 기대값으로 사용한다. 매 LateUpdate에서 저장된 double 중심의 일치와 float 변환 좌표 대비 실제 로컬 Transform의 거리 오차(≤10⁻⁵ m)를 검사한다. 결과 참조가 바뀔 때 세대 번호를 올려 Replay·카메라·회전 중 결과 유지 여부를 추적한다.

프레임 간격은 Unity LateUpdate의 단조 시계로 계측한다. 상태·프리셋·카메라·화면 방향별로 정적 구간은 3초, Playing은 0.4초 안정화 후 첫 300개 유효 간격을 모은다. Playing은 같은 조건의 여러 재생에서 합산할 수 있다. 생성·전환 프레임과 직후 간격은 별도로 기록한다. 개별 CPU·GPU 중앙값은 FrameTimingManager가 제공한 고유 타임스탬프의 양수 표본만 사용한다. P95는 nearest-rank, FPS는 유효 프레임 수/그 간격의 합이다. Unity 관리 힙, 엔진이 현재 할당한 바이트와 Android PSS는 서로 다른 측정값이다.

세 플랫폼은 [동일한 검증 입력과 상태 출력](../Assets/GolfStrategyLab/Tests/Android/ShotVerification.cs)을 사용한다. G17 정밀도로 내보낸 시작·접촉·충돌 전후·지면·구름·정지·구간 중점 상태를 [비교 스크립트](../tools/Compare-ShotVerification.ps1)에서 키별로 대조한다. Summary에는 공중 중간 표본이 없으므로 모드 간에는 공통 이벤트를 검사한다. 개발 수치 허용 오차는 위치 10⁻⁴ m, 선속도 10⁻⁴ m/s, 각속도 10⁻³ rad/s, 시간 10⁻⁴ s이며 벡터는 차이의 길이를 사용한다.

## v0.1 아키텍처 판정

계산 좌표는 미터 단위 double로 코어와 표시 계층 사이를 이동한다. ShortGameSceneContext가 Scene의 지형을 소유하고 세 View가 같은 객체를 참조한다. 현재 중심은 원래 정밀도로 보관하며 SceneCoordinates에서 Unity Vector3로 좁힌다. 위치 변경은 마커 투영을 갱신하고, 카메라·UI 변경은 계산 좌표에 쓰지 않는다. 두 실행 환경의 코어 DLL 참조, 공통 테스트, Scene 재로드 및 ADB 실기기 검사로 이 경계를 검증했다. 실제 물리 입력과 결과 형식은 DEC-02 이후 설계 대상이다.

## v0.2 Step 2.2 운동 상태와 초기 발사 속도

| 코어 타입 | 책임과 단위 |
| --- | --- |
| [Vector3d](../Assets/GolfStrategyLab/Simulation/Core/Vector3d.cs) | 세 `double` 성분을 보존하는 읽기 전용 값이다. 단위는 사용하는 필드가 정한다. 영벡터, 덧셈·뺄셈, 스칼라 곱, 길이와 길이 제곱을 제공한다. `IsFinite`는 세 성분이 모두 유한한지 검사한다. |
| [BallState](../Assets/GolfStrategyLab/Simulation/Core/BallState.cs) | 한 시점의 불변 상태다. `Time`은 발사 후 경과 시간(s), `Position`은 공 중심(m), `Velocity`는 선속도(m/s), `AngularVelocity`는 각속도(rad/s)다. 생성 시 시간이 유한하고 0 이상인지, 각 벡터가 유한한지 검사한다. |
| [LaunchVelocity](../Assets/GolfStrategyLab/Simulation/Core/LaunchVelocity.cs) | `FromAngles(speed, elevation, heading)`는 속력과 두 각도를 선속도 벡터(m/s)로 변환한다. 위치·시간·각속도를 결정할 책임은 호출자에게 있다. |

발사 위치는 지면 출발점 `Terrain.Start`에서 `GolfEquipmentSpecs.BallCenter`로 구한 중심을 사용한다. 최초 평지에서 지면의 Y는 0 m이고 중심의 Y는 0.021335 m다. 이미 중심인 좌표는 그대로 상태에 전달한다. 질량과 반지름의 단일 출처는 기존 `GolfEquipmentSpecs`다.

속력 s는 유한한 0 이상의 m/s 값이다. 수직 발사각 θ는 수평면에서 위쪽이 양수이며 유효 범위는 [−π/2, +π/2] rad이다. 수평 방향 φ는 +Z에서 +X를 향할 때 양수이며 모든 유한한 라디안 값을 허용한다. 수평 속력 h = s cos θ에서 `(vx, vy, vz) = (h sin φ, s sin θ, h cos φ)`를 구한다. 정확히 수직인 양 끝값에서는 수평 성분을 0으로 둔다. 예를 들어 (15 m/s, π/6, 0)은 (0, 7.5, 12.990381…) m/s가 된다. 상태와 발사 변환의 유효 범위를 벗어난 인수에는 `ArgumentOutOfRangeException`을 반환 경로 대신 발생시킨다.

이 변환은 좌표계의 기하학적 정의다. 예시 입력은 검산용이며 실제 샷 측정값이나 보정 계수가 아니다. 각속도 벡터의 회전 방향, 공기역학적 부호 규약과 비행·충돌·구름 모델은 해당 물리 모델 설계에서 결정한다(DEC-02).

<a id="gravity-flight"></a>

## v0.2 Step 2.3 중력 기준 비행

[GravityFlight](../Assets/GolfStrategyLab/Simulation/Core/GravityFlight.cs)는 수치적분의 정확도를 비교할 해석해를 제공한다(GSL-F04, GSL-Q01). 일정한 중력 가속도 `a = (0, −9.81, 0) m/s²`와 무한 수평면을 쓰는 이상화 모델이다. SI 단위의 `double`로 계산하며 각속도를 입력 그대로 전달한다.

| API | 입력과 반환 계약 |
| --- | --- |
| `EvaluateFreeFlight(initial, elapsedTime)` | 초기 상태에서 추가로 경과한 Δt(유한, 0 이상, s)의 `BallState`를 반환한다. 상태 시각은 `initial.Time + Δt`다. 지면 판정 없이 포물선을 평가하므로 실제 비행 구간을 사용할 때는 최초 접촉의 Δt까지만 사용한다. |
| `FirstGroundContact(initial, groundHeight)` | 지면 높이(m)를 받아 `(ElapsedTime, State)`를 반환한다. 전자는 초기 상태부터 접촉까지의 시간(s), 후자는 누적 시각·접촉 위치·충돌 응답 전 속도를 담는다. 중심 높이는 정확히 `groundHeight + GolfEquipmentSpecs.BallRadius`로 설정한다. |

자유 비행의 위치는 `p = p₀ + v₀ Δt + ½ a Δt²`, 속도는 `v = v₀ + a Δt`다. 최초 접촉은 초기 공 중심과 접촉 중심의 높이 차를 h, 초기 수직 속도를 u, 중력 크기를 g로 두고 `h + u Δt − g Δt²/2 = 0`을 풀어 구한다.

- h = 0이고 u ≤ 0이면 Δt = 0과 초기 상태를 반환한다. h = 0이고 u > 0이면 이후 하강 시점 Δt = 2u/g가 최초 접촉이다.
- h > 0이면 수직 충돌 속력 `w = √(u² + 2gh)`를 크기 조정한 벡터 길이로 계산한다. 상승·정지 출발에는 `Δt = (u + w)/g`, 하강 출발에는 동치식 `Δt = 2h/(w − u)`를 사용해 거의 같은 두 값의 뺄셈을 피한다. 접촉 직전 속도는 `(vx₀, −w, vz₀)`다.
- 지면 아래에서 시작한 접촉 조회, 비유한 지면 높이, 음수·비유한 경과 시간은 `ArgumentOutOfRangeException`으로 거부한다. 상태 성분의 유효성은 기존 `BallState`가 보장한다. 높이 차나 계산 결과가 유한한 범위를 벗어나거나 양의 접촉 시간이 0으로 언더플로하면 `OverflowException`을 발생시킨다.

DEC-02에서 이번에 정한 범위는 중력 기준해와 최초 접촉까지다. 지형 경계·표면별 충돌, 공기력·스핀 효과와 착지 후 거동은 후속 모델의 범위다. 실제 골프공의 캐리 예측 오차는 미검증이다.

<a id="rk4-flight"></a>

## v0.2 Step 2.4 수치적분과 접촉 시각

[RungeKutta4.Integrate](../Assets/GolfStrategyLab/Simulation/Core/RungeKutta4.cs)는 초기 `BallState`, 추가 경과 시간(s), 고정 간격(s), 가속도 함수 `Func<BallState, Vector3d>`를 받는다. 함수는 단계 상태의 누적 시각(s), 공 중심(m), 선속도(m/s), 각속도(rad/s)를 읽어 유한한 가속도(m/s²)를 반환한다. 재현을 위해 같은 상태에서 같은 가속도를 반환해야 한다. Unity 시계나 프레임을 참조하지 않는다.

상태 S = (p, v)의 미분은 F(S) = (v, a)다. 한 구간 길이 h에서 시작, 중간, 중간, 끝 시각에 F를 평가한다. 두 중간 상태는 각각 k₁, k₂로 시작 상태에서 h/2만큼 전진시키고, 끝 상태는 k₃로 h만큼 전진시킨다. 최종 증분은 h(k₁ + 2k₂ + 2k₃ + k₄)/6이다. 모든 단계에서 초기 각속도를 보존한다. 전체 경과 시간이 0이면 초기 상태를 반환한다. 구간 끝은 초기 시각 기준으로 정하고 마지막 구간만 요청 시각까지 줄인다.

경과 시간은 유한한 0 이상, 간격은 유한한 양수다. 호출당 최대 100,000개 구간을 허용하며 한도 초과는 예외다. 비유한 미분·상태 또는 시작 < 중간 < 끝 시각을 표현할 수 없는 구간도 예외로 종료한다. 사용자가 간격을 지정하며 제품 기본값은 미정이다.

[NumericalGravityFlight.FirstGroundContact](../Assets/GolfStrategyLab/Simulation/Core/NumericalGravityFlight.cs)는 초기 상태, 수평 지면 높이(m), 간격(s)을 받아 추가 경과 시간과 접촉 직전 상태를 반환한다. 중력의 위치 독립성을 이용해 수직 위치를 접촉 높이(지면 + 공 반지름)에 대한 상대 높이로 적분한다. 지면 아래 출발은 거부한다. 지면에서 수평·하향 출발은 즉시 접촉이고, 상승 출발은 처음 하강하며 지면 이하에 이르는 구간을 찾는다.

구간 안에서는 같은 시작 상태에서 후보 시각까지 RK4로 다시 적분하면서 이분한다. 하강 중 정확한 높이 0에 도달하거나 시간 구간 폭이 10⁻⁹ s 이하가 되면 상한 시점의 수평 위치·속도와 각속도를 사용하고 중심 Y를 접촉 높이에 맞춘다. 따라서 반환 속도에는 시간 정밀화 오차가 포함된다. 이분 64회로도 수렴하지 않거나 탐색 구간이 더 좁아지지 않으면 예외다. 탐색용 지면 아래 표본은 반환 궤적에 포함하지 않는다. 적용 범위는 일정 중력과 무한 수평면이며, 해석해의 접촉 시간은 테스트에서만 비교한다. [검증 및 비용 측정](DEVELOPMENT_LOG.md#step-2-4)

<a id="still-air-flight"></a>

## v0.2 Step 2.5 무풍 공기역학 비행

[불변 파라미터](../Assets/GolfStrategyLab/Simulation/Core/AerodynamicParameters.cs)는 밀도 ρ(kg/m³), 무차원 계수 Cd, k, ClMax를 명시적으로 받는다. 네 값은 유한한 0 이상이어야 한다. 개발용 비교 세트 `DevelopmentL0`는 각각 1.225, 0.30, 0.60, 0.30이다. ρ = 0이면 중력만 작용한다. 공의 반지름 r과 질량 m은 기존 `GolfEquipmentSpecs`에서 가져온다.

[AerodynamicFlight](../Assets/GolfStrategyLab/Simulation/Core/AerodynamicFlight.cs)의 `Acceleration(state)`는 무풍 세계 좌표계에서 중력·항력·양력 가속도의 합(m/s²)을 반환한다. 단면적 A = πr², 속력 u = |v|에 대해 항력은 크기 ½ρCdAu²로 −v 방향, 양력은 크기 ½ρClAu²로 ω × v 방향이다. 두 힘을 m으로 나눈 뒤 중력 (0, −9.81, 0)을 더한다. 이 동압·면적·계수 관계의 출처는 NASA다. [항력식](https://www1.grc.nasa.gov/beginners-guide-to-aeronautics/drag-equation/) · [양력식](https://www1.grc.nasa.gov/beginners-guide-to-aeronautics/lift-equation/)

스핀 파라미터 S = r|ω × v|/u², Cl = min(kS, ClMax)로 둔다. 구현에서는 두 벡터를 크기 조정해 외적 방향과 횡방향 각속도 ω⊥를 구하고 `u Cl = min(u ClMax, k r |ω⊥|)`를 사용한다. 정지하면 두 공기력이 0이다. 무회전이나 속도와 평행한 회전에서는 양력이 0이다. 표현 범위를 넘는 가속도는 예외로 검출한다.

+X 오른쪽, +Y 위, +Z 전방의 코어 축에서 표준 성분 외적을 사용한다. +Z 진행 시 −X 회전은 위쪽 양력(백스핀), +X는 아래쪽(탑스핀), +Y는 오른쪽, −Y는 왼쪽 양력을 만든다. RPM에 2π/60을 곱해 rad/s로 변환한다. 비행 중 각속도를 보존하며 Unity 회전 표시와의 대응은 미검증이다.

`EvaluateFreeFlight(initial, elapsedTime, stepSize)`는 RK4 자유 비행을, `FirstGroundContact(initial, groundHeight, stepSize)`는 무한 수평면의 접촉까지 경과 시간·충돌 응답 전 상태·가속도 평가 횟수를 제공한다. 공기력 함수는 각 RK4 단계의 실제 세계 좌표와 누적 시각을 받는다. 중력 경로는 기존의 상대 높이 정밀도를 유지한다. 두 경로 모두 같은 구간 탐색과 이분법(시간 폭 10⁻⁹ s, 최대 64회)을 쓴다. 구간 끝의 하강 교차를 검출하므로 한 구간 내 복수 교차나 임의 지형의 충돌 검출은 보장 범위 밖이다.

RK4의 양수 격자 끝이 요청 시각보다 정확히 한 double 표현값 작고 요청 시각을 구간 수로 나눈 값이 지정 간격과 같으면, 마지막 구간을 요청 시각까지 연장한다. 최대 구간 수 판정에도 같은 규칙을 쓴다. 독립적인 양의 잔여 구간에는 기존 중간 시각 전진 검사와 횟수 제한을 적용한다.

DEC-02의 이번 결정은 일정 계수·상한 있는 선형 양력의 개발 모델(L0)까지다. Lyu 등의 무풍 실험은 13개 공 모델, 속력 18–91 m/s, 회전 1500–4500 rpm을 다뤘고 계수가 속력·스핀·공 모델에 따라 달라졌다. 저속 숏게임, 범위 밖 회전수와 비행 중 감속 구간에 이 연구의 측정 정확도를 적용할 수 없다. 이 단계에는 해당 데이터 피팅, 스핀 감쇠, 역 Magnus 효과가 포함되지 않는다. [Lyu et al. (2018)](https://doi.org/10.3390/proceedings2060238) · [수치 비교와 비용](DEVELOPMENT_LOG.md#step-2-5)

<a id="impact-bounce"></a>

## v0.2 Step 2.6 수평면 충돌과 반복 바운스

[ImpactModel.Resolve](../Assets/GolfStrategyLab/Simulation/Core/ImpactModel.cs)는 정확히 `groundHeight + BallRadius`에 있는 하향 상태(vy < 0)에 순간 충격량을 적용한다. 위치와 시각은 보존된다. 접촉면은 정지한 무한 수평면이며 n = (0,1,0), 접촉점의 중심 기준 위치는 rc = −rn이다. 질량 m·반지름 r은 `GolfEquipmentSpecs`에서 가져온다. 균질 강체 구를 가정해 I = 2mr²/5로 고정한다.

1. 법선 충격량의 크기는 Jn = −(1+e)m vy, 반발 직후 vy′ = −e vy다.
2. 접촉점 속도 v + ω × rc의 XZ 성분을 vt라 한다. 미끄러짐을 없애는 충격량은 Jstick = −vt/(1/m + r²/I) = −(2m/7)vt다. Jt는 이 벡터의 방향을 유지하며 크기를 μJn 이내로 제한한다. vt = 0일 때는 충격량도 0이다.
3. J = Jn n + Jt에서 v′ = v + J/m, ω′ = ω + (rc × J)/I다. 법선 충격량의 중심 기준 토크는 0이다. +Z 순수 구름에서는 +X 각속도와 vz = rωx가 접촉점 속도를 상쇄한다. 각속도 단위는 rad/s다.
4. `ImpactResult`는 전후 상태, 법선·접선 충격량(N·s), 전후 미끄러짐 벡터(m/s)를 제공한다. 운동에너지는 K = (m|v|² + I|ω|²)/2로 전후를 비교한다.

[불변 파라미터](../Assets/GolfStrategyLab/Simulation/Core/BounceParameters.cs)의 L0 비교값은 e = 0.40, μ = 0.30, 관성모멘트 계수 0.40, 종료 수직 속력 0.30 m/s, 최대 충돌 32회다. e는 [0,1], μ·종료 속력은 유한한 0 이상, 최대 횟수는 양의 정수다. 관성모멘트 계수는 균질 구 가정에 속하며 지형별 물성 매핑은 v0.3의 검토 대상이다.

[BounceModel.ToGroundEntry](../Assets/GolfStrategyLab/Simulation/Core/BounceModel.cs)는 최초 접촉과 지면 높이, 충돌 파라미터, 비행 모델, 적분 간격을 받는다. 접촉 상태 vy = 0이면 충돌 기록 없이 그대로 지면 운동에 진입한다. 상승·관통·접촉면 위 입력은 거부한다. 반발 vy′가 임계값을 초과하면 `AerodynamicFlight.FirstGroundContact`로 다음 하향 접촉까지 비행한다. 인접한 충돌 기록의 After와 Before가 각 공중 구간의 시작·끝 상태(좌표·누적 시각)를 제공한다.

vy′ ≤ 임계값이면 마지막 충돌 직후 상태에서 수직 속도만 0으로 둔다. 생략한 에너지 mvᵧ′²/2는 `BounceResult.OmittedVerticalEnergy`(J)에 별도로 기록한다. `ElapsedTime`은 최초 접촉부터 진입까지, `GroundEntry.Time`은 발사부터 누적 시각이다. 지면 운동 진입 뒤의 이동·정지·홀아웃은 후속 범위다. 허용 횟수의 마지막 충돌에서 진입 조건을 충족하면 정상 반환하고, 추가 충돌이 필요하면 예외로 종료한다. 비행 계산 실패와 시각 정체도 예외로 전달한다.

연구는 단순화의 한계를 검토하는 데 사용했다. Penner는 착지 후 바운스와 구름을 함께 다루며 잔디 변형의 영향을 논의한다. Biber 등의 그린 실측은 이탈 시 접촉점 미끄러짐을 관찰했고, 점접촉 연구는 접촉 중 미끄러짐 반전을 설명하는 데 표면의 변형 거동이 중요함을 분석했다. 이 단계의 L0 모델에는 잔디의 탄성·소성 변형, 유한 접촉 시간·침투, 접촉 중 미끄러짐 반전과 실제 공의 내부 질량 분포가 포함되지 않는다. 실측 계수 피팅과 실제 샷 정확도는 미검증이다. [Penner (2002)](https://doi.org/10.1139/p02-035) · [그린 바운스 측정 연구](https://doi.org/10.1007/s12283-023-00442-4) · [변형 가능한 마찰면의 점접촉 모델](https://doi.org/10.1093/imamat/hxad020)

<a id="ground-motion"></a>

## v0.2 Step 2.7 수평면의 미끄러짐·구름·정지

[GroundMotionModel.ToRest](../Assets/GolfStrategyLab/Simulation/Core/GroundMotionModel.cs)는 `BounceResult.GroundEntry` 또는 같은 계약의 초기 상태를 받는다. 공 중심은 정확히 지면 높이 + 반지름이고 vy = 0이어야 한다. 균일한 무한 수평면에서 기존 질량 m, 반지름 r, 중력 g, `ImpactModel`의 접촉점 rc = (0, −r, 0)와 관성모멘트 I = 2mr²/5를 사용한다.

1. **미끄러짐.** 접촉점 미끄러짐 s는 v + ω × rc의 수평 성분이다. F = −μmg s/|s|, a = F/m, α = (rc × F)/I이다. ds/dt는 s의 반대 방향이므로 Tslide = 2|s₀|/(7μg)까지 가속도와 토크가 일정하다. 구현은 전 구간 Δv = −I s₀/(I + mr²), Δω = (rc × mΔv)/I로 계산한다. 중간 시각 t에는 두 증분에 t/Tslide를 곱하며, 변위는 (v₀ + at/2)t다. 중심의 선속력이 도중에 0을 지나도 접촉점이 미끄러지는 동안 마찰은 계속 작용한다.
2. **순수 구름.** 진입 수평 속도 방향을 유지하면서 u = max(0, u₀ − ar t)로 감속한다. 구름 시간은 u₀/ar, 이동 거리는 u₀²/(2ar)다. ωx = vz/r, ωz = −vx/r로 갱신한다. 순수 구름 진입 속력이 0이면 구름 구간의 길이와 시간도 0이다.
3. **수직축 스핀.** 초기값의 부호를 보존하면서 |ωy|를 초당 β만큼 줄여 0에서 멈춘다. 이 감쇠는 모든 구간에서 동시에 진행되며 다른 성분과 결합하지 않는다. 병진 정지는 Tslide + Troll, 완전 정지는 max(Tslide + Troll, |ωy₀|/β)다. 병진 정지 후 남은 스핀이 소멸할 때까지 중심은 고정된다.

[GroundMotionParameters](../Assets/GolfStrategyLab/Simulation/Core/GroundMotionParameters.cs)의 합성 비교값은 지속 미끄러짐 마찰계수 μ = 0.25, 구름 유효 감속도 ar = 0.60 m/s², 수직축 각감속도 β = 20 rad/s²다. 세 값은 유한한 양수로 제한하며 충돌 순간의 마찰계수와 별도로 관리한다. 모두 L0 가정이다.

`GroundMotionResult`는 Initial, RollingEntry, TranslationStop, FinalStop 상태와 각 구간의 경과 시간, 수평 변위 벡터를 제공한다. 상태의 Time은 누적 시각, `Evaluate(t)`의 t는 지면 진입 이후 경과 시간이다. t=0에서는 원래 상태, 최종 정지 이후에는 정지 시각의 상태를 반환한다. 음수·비유한 경과 시간, 계산 범위 초과, 양의 구간을 구분할 수 없는 시각은 예외로 처리한다. 구간 변위는 부호 있는 벡터다. 방향 반전·곡선에서 경로 길이가 필요하면 시각별 궤적을 따라 계산해야 한다.

접촉점의 X와 Z 성분 **각각**에 대해 잔여량이 4 × 2⁻⁵² × max(|해당 중심 속도|, |해당 회전 기여|) 이내일 때만 미끄러짐을 생략한다. 전환 시 속도 상쇄에도 같은 성분별 반올림 규칙을 적용하고, 회전 XZ를 구름 제약에 맞춘다. 절대 저속 문턱은 두지 않는다. 큰 전방 속도와 독립적인 작은 측면 미끄러짐은 그대로 계산한다.

Penner는 수평 그린에서 구름 감속도를 일정하게 근사했고, 착지 후 이동 연구에서는 바운스와 이어지는 구름을 함께 다뤘다. 본 구현의 미끄러짐 식은 균질 구의 병진·회전 운동방정식에서 얻었으며, 개발 파라미터는 해당 연구 데이터에 피팅하지 않았다. 공기력·경사·잔디 변형·홀 상호작용은 지면 모델 범위 밖이며 지면 종류별 계수와 실측 예측 오차는 미정이다. [The physics of putting](https://doi.org/10.1139/p01-137) · [The run of a golf ball](https://doi.org/10.1139/p02-035)

<a id="level-putting"></a>

## v0.2 Step 2.8 수평면 퍼팅

[PuttingModel.ToRest](../Assets/GolfStrategyLab/Simulation/Core/PuttingModel.cs)는 지면 출발점 (X, Y, Z) m, 초기 볼 속력(m/s), 수평 방향(rad), 초기 회전 조건, `GroundMotionParameters`를 받는다. `GolfEquipmentSpecs.BallCenter`로 공 중심을 지면보다 반지름만큼 높이고, `LaunchVelocity.FromAngles(speed, 0, heading)`로 수직 속도가 0인 수평 속도를 구한다. 방향 0은 +Z, 양의 방향은 +X 쪽이며 음의 방향도 허용한다. 속력은 유한한 0 이상, 방향과 출발점은 유한해야 한다.

호출자는 `PuttingSpin.PureRolling` 또는 `PuttingSpin.NoSpin`을 명시한다. 전자는 기존 지면 모델의 구름 규약 ω = (vz/r, 0, −vx/r)을 사용한다. 후자는 ω = 0에서 시작해 양의 속력이면 먼저 미끄러진다. 초기 시각은 0 s다. 이렇게 만든 상태와 **원래 지면 높이**를 `GroundMotionModel.ToRest`에 전달한다. 결과는 기존 `GroundMotionResult`이며 `Initial`, `SlideDuration`, `SlideDisplacement`, `RollingEntry`, `FinalStop`, `TotalDuration`, `Evaluate(t)`를 그대로 사용한다. [지면 운동 계약](#ground-motion)

합성 비교에는 `GroundMotionParameters.DevelopmentL0`의 미끄러짐 마찰계수 0.25, 구름 감속도 0.60 m/s², 수직축 각감속도 20 rad/s²를 사용한다. Penner의 수평면 분석은 순수 구름과 일정 감속을 가정한다. 여기서 두 회전 조건은 지면 접촉 시점의 비교 입력이며, 퍼터 로프트·임팩트·초기 공중 구간·미세 바운스는 예측 범위 밖이다. 실제 그린 스피드와 Stimpmeter 측정값의 대응은 추후 보정 대상으로 남긴다. DEC-02는 부분 설계 상태다. 정지 위치는 운동 결과이며 홀 좌표와 일치해도 타수나 홀아웃 이벤트를 생성하지 않는다. 홀 포획·립아웃·통과와 후속 타수는 DEC-04에서 검토한다. [Penner, The physics of putting](https://doi.org/10.1139/p01-137)

<a id="single-shot"></a>

## v0.2 Step 2.9 단일 샷 통합

[ShotSimulator](../Assets/GolfStrategyLab/Simulation/Core/ShotSimulator.cs)는 재사용 가능한 코어 객체다. 불변 `ShotSettings`로 공기역학·충돌·지면 운동 파라미터와 비행 간격(s)을 전달한다. 생성할 때 무한 평면의 높이(m) 또는 Scene과 공유할 `FlatTestTerrain` 인스턴스를 선택한다. 기록 모드와 수집 상태는 호출마다 독립적이다.

| 진입점 | 모델 호출과 이벤트 |
| --- | --- |
| `Simulate(initial, mode)` | 공 중심의 `BallState`에서 시작한다. 발사 속도는 기존 `LaunchVelocity`로 생성할 수 있다. 비행이 필요하면 `AerodynamicFlight`로 최초 접촉을 구한 뒤 `BounceModel`이 `ImpactModel`의 충돌 응답과 후속 비행을 반복한다. `GroundMotionModel.ToRest`가 지면 진입 이후를 계산한다. |
| 지면에 이미 접촉한 초기 상태 | vy = 0이면 바로 지면 모델을 사용한다. 하향 접촉이면 초기 시각에 실제 충돌을 기록하고, 상승 출발이면 이후의 하강 접촉을 찾는다. |
| `Putt(groundStart, speed, heading, spin, mode)` | 지면 출발점·속력·방향·회전 조건을 `PuttingModel`에 전달한다. 공통 지면 결과를 사용하며 최초 접촉은 null, 캐리·가속도 평가 횟수·충돌 수는 0이다. |

[ShotResult](../Assets/GolfStrategyLab/Simulation/Core/ShotResult.cs)는 초기 상태, 최초 접촉(시각은 `FirstContact.Value.Time`), 읽기 전용 충돌 이력(`Impacts.Count`), 지면 진입·구름 진입·병진 정지·최종 정지, 지면 해석 결과와 총 경과 시간을 제공한다. 모든 상태는 코어 누적 시각(s)을 사용하며 `ElapsedTime`은 최종 시각에서 초기 시각을 뺀 값이다. 캐리는 시작→최초 접촉, 런은 최초 접촉→정지의 **수평 변위 벡터**다. 퍼팅·지면 출발의 런은 시작→정지다. `CarryDistance`는 캐리 벡터의 크기, `TotalDisplacement`는 발사→정지의 XZ 변위다. 구간별 길이 합산이나 곡선 경로 길이와 구별한다.

결과는 설정·평면 높이·기록 모드·실제 RK4 구간 수에서 집계한 가속도 평가 횟수(접촉 정밀화 포함)를 보존한다. 공기력과 충돌 설정은 비행·충돌 경로에서만 사용된다. 샷 예측 근거 등급은 개발 가정 L0이며 기존 장비 규격의 출처는 [공·홀 규격](#공홀-규격과-위치-표시)에서 별도로 관리한다. 유효하지 않은 입력·시각 정체·계산 한도 초과는 기존 모델의 예외로 전달한다. 성공한 계산에서만 정지 상태를 반환한다.

**기록 및 시간 계약.** Summary는 주요 이벤트와 해석적 지면 결과를 보존하고 `Segments`는 비어 있다. Trajectory는 같은 계산에서 [ShotSegment](../Assets/GolfStrategyLab/Simulation/Core/ShotSegment.cs)를 보존한다. 최초 비행은 Flight, 각 재비행은 개별 Bounce다. 두 종류 모두 적분 시작, 채택된 간격 끝, 정밀화된 접촉 상태만 기록한다. 지면을 넘어간 시험 끝점·이분 탐색 표본은 버린다. Sliding·Rolling·SpinOnly는 양의 시간이 있을 때만 경계 표본 2개로 나타내며, 내부 시각은 `GroundMotionResult.Evaluate`로 계산한다. 마지막 Rest는 최종 정지 표본 1개다. 전체 표본 수는 각 구간의 저장 표본 수 합계로, 인접 구간의 경계 표본을 각각 센다.

`EvaluateForPlayback(time)`은 Trajectory의 **누적 시각**을 받는다. 구간은 [시작, 끝)이며 공유 경계에서는 다음 구간의 시작 상태를 선택한다. 각 충돌의 Before·After는 같은 시각과 좌표의 별도 이벤트 상태다. 마지막 충돌 뒤에는 미세 바운스를 생략한 GroundEntry가 재생에 쓰인다. 공중에서는 한 구간 안에서만 저장 표본 사이의 위치·속도를 선형 보간한다. 정지 시각 이후는 FinalStop, 초기보다 이른 시각과 비유한 시각은 예외다. 재생용 보간은 적분이나 경계 판정에 쓰이지 않는다.

**지형 계약.** Scene 지형 사용 시 출발 XZ는 닫힌 Bounds 안에 있어야 하며 계산 평면은 해당 GroundHeight다. 초기·최초 접촉·지면 진입·최종 XZ의 Surface는 코어 Sample로 조회한다. 지형 미사용·범위 밖 또는 해당 이벤트 부재 시 표면값은 null이다. `RestOnInfinitePlane`은 지형 미지정, `RestWithinTestTerrain`은 검사 범위 내, `PathLeftTestTerrain`은 경로 중 하나라도 밖인 경우다. 두 모드 모두 공중의 실제 채택 표본을 확인한다. 지면은 직선 구름의 양 끝과 미끄러짐 X·Z 각각의 속도가 0이 되는 내부 극값까지 검사한다. 밖으로 나갔다 돌아와도 이탈 상태를 유지하고 무한 평면의 개발 계산은 끝까지 보존한다. 공중 표본 사이의 모든 연속 경계 교차는 보장하지 않는다. 경계 충돌·OB·벌타·표면별 계수·홀 판정은 이 상태에 부여하지 않는다.

<a id="shot-playback"></a>

## v0.2 Step 2.10 ShortGameTest 샷 재생

`ShortGameSceneContext`는 Scene 전용 `FlatTestTerrain`과 그 인스턴스로 지연 생성한 `ShotSimulator` 하나를 소유한다. [ShotPlaybackController](../Assets/GolfStrategyLab/Presentation/ShotPlaybackController.cs)는 선택한 L0 합성 프리셋으로 Trajectory 결과를 계산해 보존한다. 접근 샷은 기존 공 중심·발사 속도·스핀 규약, 퍼트는 기존 PureRolling 입력과 지면 모델을 사용한다. 지형 이탈은 경고 상태, 계산 실패는 오류 상태로 전환한다. 둘 다 이전 결과·선을 지우고 선택 프리셋 출발점으로 돌아간다.

재생은 Unity 게임 시간 기준 1배속이다. 시각은 초 단위 double로 누적하며 `EvaluateForPlayback(Initial.Time + Elapsed)`의 공 중심을 `GolfLandmarksView.SetBallCenter`로 전달한다. 종료 프레임에서는 `FinalStop.Time`을 직접 사용한다. 충돌 시각은 코어의 다음 구간 우선 규약을 따르고, 경과 시간이 0인 결과는 즉시 Finished다. 공 Transform과 마커 투영에서만 Unity float 좌표를 사용한다. Rigidbody·Collider 응답·Unity 중력 및 공 회전 애니메이션은 이 경로에 참여하지 않는다.

Play/Pause/Resume은 하나의 버튼이다. Replay는 같은 결과로 시각만 되돌리고, Reset·프리셋 변경·컨트롤러 비활성화는 결과·궤적을 비우고 선택한 시작점을 복원한다. Scene 재로드는 초기 Baseline/Ready 상태다. 카메라 선택·해상도 변경은 화면 구도만 갱신한다.

[ShotTrajectoryView](../Assets/GolfStrategyLab/Presentation/ShotTrajectoryView.cs)는 공중 각 구간의 채택된 Samples로 별도의 선을 만든다. 최초 비행은 청록 실선, 바운스는 주황 파선, 미끄러짐은 분홍 짧은 파선, 구름은 연노랑 점선이다. 지면 구간은 `GroundMotionResult.Evaluate`로 초당 60구간을 기준으로 표본화한다(구간당 최소 2, 최대 4094분할). 미끄러짐 속도의 X·Z 부호가 바뀌면 해당 좌표의 반전 시각도 넣는다. 착지는 삼각형, 정지는 사각형으로 표시하고 세 시점에서 형태가 보이도록 표식 면을 기울인다. 선·표식은 풀에서 재사용하며 공유 URP 재료와 MaterialPropertyBlock을 사용한다. 색·두께·패턴은 모두 표시 속성이다.

[ShotPlaybackControls](../Assets/GolfStrategyLab/Presentation/ShotPlaybackControls.cs)는 기존 카메라 Canvas와 InputSystemUIInputModule을 공유한다. 위쪽 카메라 바와 아래쪽 샷 패널을 Safe Area 안에 배치하고, 두 영역을 제외한 공간에 뷰를 맞춘다. Player는 결과가 표시되는 동안 고정된 1.1 m 좌측 오프셋으로 정면 비행과 공이 겹치는 정도를 줄인다. 자동 추적은 없다. 결과 표시는 코어의 CarryDistance, Run.Length, TotalDisplacement.Length, ElapsedTime 및 전체 충돌 횟수를 사용한다. [재생 검증 및 실제 화면](DEVELOPMENT_LOG.md#step-2-10)

<a id="v03-lie-shot"></a>

## v0.3 설계안 · 출발 라이, 샷 선택, 접촉 표면

**Step 3.1에서 검토한 설계 이력.** 채택한 값과 실행 계약은 [v0.3 구현](#v03-implementation)에 기록한다. 출발 라이는 공이 어떤 조건으로 움직이기 시작하는지 결정한다. 그 뒤의 반발·마찰·구름은 공이 실제로 접촉한 위치의 표면에 따른다. 예를 들어 Rough에서 Pitch를 해 Green에 처음 떨어지면 발사 조건에는 Rough/Pitch를, 첫 충돌에는 Green을 적용한다. 다음 바운스가 Fairway에 떨어지면 그 충돌부터 Fairway를 조회한다. 같은 입력·설정 버전은 하나의 결정적인 샷을 만든다. [요구사항과 DEC-02](REQUIREMENTS.md#v02-acceptance) · [단계별 구현 계획](ROADMAP.md#v03-steps)

### 기존 코드에서 달라질 지점

| 현재 책임 (v0.2 기준 커밋 `8c92f22`) | 권장 변경 경계 |
| --- | --- |
| `FlatTestTerrain.Sample`은 닫힌 `TerrainBounds` 안에서 높이와 `TerrainSurface`를 반환한다. Green 타원, Fairway 직사각형, 나머지 Rough 순서다. 밖이거나 비유한 XZ이면 null이다. | 영역 정의를 코어 한 곳에 두고 점 조회와 경계 교차 계산이 함께 사용한다. 기존 3표면 레이아웃과 제안 4표면 레이아웃을 구별한다. |
| `ShotSimulator`는 공기력 모델을 한 번 만들고 최초 접촉 후 `settings.Bounce` 하나로 반복 충돌, `settings.Ground` 하나로 정지까지 계산한다. `Putt`는 `PuttingModel.ToRest`로 직접 간다. | 기존 생성자·Simulate·Putt의 균일 물성 동작을 보존한다. 표면별 정책은 명시적으로 선택한다. 같은 초기 상태를 두 경로에 주어 비교할 수 있어야 한다. |
| `ShotSettings`는 공기·바운스·지면·간격을 보존한다. `ShotResult`의 Initial/Contact/GroundEntry/FinalSurface는 해당 위치의 조회값이다. | 위치 라벨과 실제 적용 물성을 구분한다. 선택 입력·발사 조건·프로파일 버전, 각 충돌과 각 지면 구간의 표면·물성 참조를 결과에 보존한다. |
| `AerodynamicFlight`는 무풍 비행과 수평면 최초 접촉, `ImpactModel.Resolve`는 한 접촉의 충격량을 계산한다. `BounceModel.ToGroundEntry`는 같은 파라미터로 Resolve를 반복한다. | 비행식·충격량 식은 유지한다. 반복 루프에서 **매번 incoming.Position.X/Z**로 e와 충돌 μ를 선택해 Resolve에 전달한다. 접촉 수 제한과 반발 종료 임계값은 샷 전체 정책으로 둔다. |
| `GroundMotionModel.ToRest`와 `GroundMotionResult.Evaluate`는 한 물성의 해석해다. `ShotSegment`와 Unity의 `ShotTrajectoryView.DrawGround`도 단일 GroundMotion과 전역 SlideDuration/RollDuration을 참조한다. | 단일 표면 해를 부분 구간 평가에 재사용한다. 다중 표면 결과에서는 각 구간이 자기 시작 상태·시각을 소유하고, 재생기와 선 생성기가 해당 구간을 평가하게 한다. |
| `PuttingModel`은 지면 출발점→중심·수평 속도·초기 스핀을 만든 후 지면 계산까지 호출한다. `ShortGameSceneContext`가 지형·Simulator를 소유하고 `ShotPlaybackController.Calculate`가 프리셋을 구성한다. | 퍼팅의 초기화 부분을 공유해 동일한 위치별 지면 경로로 보낸다. 기존 균일 퍼팅 API는 유지한다. 선택 UI는 Context의 코어에 입력을 보내고 Result만 읽는다. Replay는 보존한 결과를 사용한다. |

### 입력에서 초기 상태까지

타입 이름은 기존 Core의 `*Parameters`, `*Model`, `*Result` 명명에 맞춘 후보이다. 최소 관계는 **ShotInput → 라이 확인 → 샷 기준 조건 + 라이 보정 → LaunchConditions → BallState → ShotSimulator**다.

| 개념 | 소유 데이터와 계약 (제안) |
| --- | --- |
| `LieType` | Fairway, Rough, BareGround. 출발 순간에 고정한다. 일반 Scene에서는 지면 출발점의 Sample에서 결정한다. UI에서 라이를 선택하면 그 라이의 유효 시작점을 선택하고 실제 조회와 일치하는지 확인한다. 불일치는 계산 전 오류다. |
| `TerrainSurface` | Green, Fairway, Rough, BareGround. 좌표마다 달라지는 실제 지면이다. Green에서의 기존 퍼팅은 출발 표면 Green·어프로치 라이 없음으로 표현한다. 후속 퍼팅 선택·홀 판정·타수는 DEC-04에 남긴다. |
| `ShotType` | Putting, BumpAndRun, Pitch, Lob. 서로 다른 초기 운동 조건을 지정하며 모든 조합에서 같은 비행·접촉·지면 계산을 쓴다. |
| `ShotInput` | 지면 출발점(m), 유한한 조준 방향 φ(rad), 무차원 강도 q ∈ [0,1], 선택 샷과 출발 라이. 출발점은 유한·지형 내부·조회 높이와 일치해야 한다. +Z가 방향 0, +X 쪽이 양수다. |
| `LaunchConditions` | 합성 볼 속력(m/s), 수직 발사각 θ(rad), 실제 수평 방향(rad), 세계 각속도 벡터(rad/s). `GolfEquipmentSpecs.BallCenter`로 중심을 한 번 구하고 `LaunchVelocity.FromAngles`로 속도를 만들어 초기 시각 0의 BallState를 구성한다. |
| `SurfaceProperties` | 한 TerrainSurface의 반발계수 e, 충돌 마찰계수, 지속 미끄러짐 마찰계수, 구름 감속도(m/s²), 수직축 스핀 각감속도(rad/s²). 불변 프로파일 ID·버전과 근거를 함께 관리한다. |

**강도의 의미.** q는 해당 샷의 합성 출력 범위를 선택하는 조작량이다. 첫 후보는 샷별 유한한 기준 최대 볼 속력 U를 두고 u = qU로 시작하는 것이다. 기준 각도·스핀은 샷별 상수 또는 강도별 소수의 기준점 사이 보간을 비교한다. q=0은 모든 라이·샷에서 정지 상태로 귀결한다. 목표 거리를 표시할 경우 비교 시나리오의 기준 거리로만 쓰고 정지 위치는 순방향 계산으로 구한다. 클럽 헤드 속도·명목 로프트·동적 로프트는 측정 시 별도로 기록할 변수다.

| 샷 | 기준 조건 후보 | 라이와의 상호작용에서 검토할 항목 |
| --- | --- | --- |
| Putting | θ=0, 시작부터 접촉. PureRolling 또는 NoSpin을 명시하고 기존 퍼팅 규약을 사용한다. | 세 라이에서 같은 회전 조건으로 비교한다. 출발 속력 보정과 미끄러짐 마찰을 따로 바꿔 이중 반영 여부를 확인한다. |
| BumpAndRun | 낮은 양의 발사각과 구름을 관찰할 수 있는 볼 속력·백스핀 기준점 | 라이별 속력비·각도차·스핀비가 최초 캐리와 이후 구름에 주는 영향 |
| Pitch | 중간 발사각의 공중 출발과 백스핀 기준점 | 같은 강도에서 라이별 발사 조건 변화와 착지 표면 효과를 각각 비교 |
| Lob | 높은 발사각의 공중 출발과 별도의 속력·스핀 기준점 | 고각·저속에서 자료가 지지하는 입력 범위, Pitch와의 구분 가능성 |

첫 보정 후보는 샷 기준 속력에 라이 속력비를 곱하고, 발사각에 라이 각도차를 더하며, 백스핀에 라이 스핀비를 곱하는 방식이다. Fairway 기준의 중립 보정(비율 1, 각도차 0)과 비교한다. 공통 라이 보정으로 설명되지 않는 경우에만 특정 (라이, 샷)의 예외를 표에 남긴다. 예외의 출처·적용 범위를 기록하고 공통 보정과 중복 적용하지 않는다. 방향 보정은 기본 0, 사이드·수직축 스핀도 기본 0을 제안한다. 백스핀 축은 기존 −X(+Z 진행 기준)를 실제 방위에 따라 회전시킨다. RPM 입력 자료는 2π/60으로 한 번만 변환한다. Putting의 각도·회전 제약은 보정 후에도 유지한다. 모든 출력은 유한, u ≥ 0, 공중 샷의 θ ∈ (0, π/2]를 검사한다(q=0은 별도 정지). 미정 계수·알 수 없는 열거값·범위 밖 강도는 이유와 함께 거부한다. 선수별 편차·무작위 방향 오차는 v0.4 범위다.

### 테스트 지형과 공정한 12조합 비교

- **레이아웃 후보(L0)**. 기존 X [−15,15], Z [−5,35], 높이 0 m, Start (0,0,0), Hole (0,0,20), 그린 타원(중심 XZ=(0,20), 반경 10·8 m)과 Fairway [−6,6] × [−5,20]을 유지한다. 기존 Rough 내부의 X [8,12], Z [0,4]에 4 × 4 m 맨땅을 제안한다. 중심 (10,0,2)는 BareGround, 바깥 인접점 (12.25,0,2)는 Rough다. 기존 세 프리셋의 X=0 경로와 분리돼 있다.
- **분류·표현**. 외곽 검사 후 Green → BareGround → Fairway → Rough 순으로 닫힌 경계를 판정한다. 기존 enum의 Green=0, Fairway=1, Rough=2를 유지하고 BareGround를 뒤에 추가한다. 0.25 m 셀에 맞춘 후보에서 맨땅은 256셀·512삼각형·16 m²를 Rough에서 옮긴다. 전체 19,481정점·38,400삼각형·1,200 m²는 유지한다. Mesh는 각 삼각형 중심에서 같은 Sample을 부르고 레이아웃별 유효 표면 목록과 Material 순서를 맞춘다. 기존 3슬롯 고정 배열·Scene 재료·열거값 전체를 순회하는 검사를 함께 검토한다. 타원 가장자리의 중심 표본 근사 오차는 기존처럼 허용하고 물리 판정은 코어에서 한다.
- **통제 실험**. 각 행 Fairway/Rough/BareGround에 각 열 Putting/BumpAndRun/Pitch/Lob를 모두 실행한다. 발사 조건 단위 검증에서는 동일 좌표·방향·q·지면 높이·도착 물성에서 라이 인자만 주입하고, 샷 비교는 같은 라이에서 열만 바꾼다. 다음 실험은 같은 BallState를 고정하고 접촉 표면 표만 바꾼다. 마지막으로 실제 레이아웃에서 Fairway (0,0,2), Rough (7,0,2), BareGround (10,0,2) 같은 시작점을 확인해 12조합을 통합한다. 이때도 같은 +Z와 강도를 사용하고 시작점 상대 캐리·런·전체 변위, 첫 착지 표면, 전환 이력과 이탈 여부를 기록한다. 서로 다른 지점에서 홀을 바라보게 하면 방위와 통과 표면이 함께 변하므로 이 결과만으로 라이 효과를 추정할 수 없다. 12조합은 전략 적합성 순위가 아니다.

기존 Baseline·High arc·Putting의 표면 라벨은 이 후보에서 그대로다. 서로 다른 물성을 선택하면 X=0에서도 Fairway→Green 이동 결과가 달라질 수 있으므로, 프리셋의 수치 보존은 균일 물성 경로에서 판정한다. 예를 들어 3.5의 구름 경계 시험은 u=2 m/s, d=1 m, a₁=1 m/s², a₂=0.5 m/s²라는 합성값으로 구성할 수 있다. 경계 속력은 √2 m/s이고 경계를 지난 뒤 2 m 더 굴러 시작점에서 3 m에 멈춰야 한다. 이 수치는 표면 계수 후보 선정과 독립된 시험용 예시다.

### 위치별 물성 선택과 경계에서의 상태 인계

네 표면의 이름→물성 묶음은 코어의 작은 명시적 표로 시작한다. e ∈ [0,1], 충돌 μ ≥ 0, 미끄러짐 μ·구름 감속도·스핀 감속도 > 0 및 유한성을 기존 파라미터 생성 규약으로 검사한다. 누락된 표면은 설정 오류다. 호환 실험에서는 네 행에 동일한 v0.2 DevelopmentL0 값을 넣고, 전환 검출 실험에서는 한 항목만 다른 **시험 전용** 값을 쓴다. 공기력·관성모멘트·비행 간격은 표면 표 밖에 둔다. 출발이 지면 접촉·vy=0이면 충돌 없이 지면 경로로, 실제 하향 접촉이면 그 점에서 충격량을 계산한다.

1. **다음 사건 찾기.** 현재 표면의 해석해로 현재 Sliding/Rolling 단계의 끝까지 후보 운동을 구한다. 움직임이 없는 SpinOnly는 현 표면에서 마친다. 각 수평 성분이 시간의 최대 이차식이므로 사각형의 네 변은 성분 방정식의 근과 다른 축 범위로 검사한다. 타원에 궤적을 대입하면 최대 4차식이다. 도함수의 실근으로 시간 구간을 단조 구간으로 나눠 끝점·극점의 근과 부호가 바뀌는 근을 격리·정밀화하는 방식을 우선 검토한다. 끝점 두 개만 비교하면 같은 표면에 재진입하거나 얇은 영역을 관통한 사건을 놓친다.
2. **표면 소유권.** 모든 후보를 시간순으로 묶고 각 근 전후의 **인접 열린 시간 구간** 안에서 Sample을 비교한다. 우선순위에 가려진 경계, 접선 접촉처럼 양쪽 유효 표면이 같으면 전환하지 않는다. 꼭짓점의 동시 교차는 하나의 사건이다. 경계 위의 순간 충돌·위치 라벨은 닫힌 집합 우선순위를 따르고, 그 점에서 출발하는 양의 시간 이동은 진행 쪽 열린 구간의 표면을 사용한다. 경계를 따라가는 구간은 해당 선분의 점 분류를 따르며 끝점에서 다시 평가한다. 속도가 순간 0인 반전점은 이후의 해석 궤적으로 진행 쪽을 정한다.
3. **재시작.** 가장 이른 유효 교차까지만 기존 해석해를 평가한다. 그 시각의 p, v, ω(수직축 스핀 포함), 누적 시간을 보존해 다음 표면으로 인계한다. 경계 자체에서 추가 충격량을 주지 않는다. 자연 구간 끝과 경계가 겹치면 동일 시각의 전환 상태를 한 번 만들고 다음 운동 단계·표면을 함께 선택한다. 구름 제약 및 기존 반올림 잔여 처리 규칙을 보존한다. 동일 물성인 인접 표면은 이력만 남기고 운동을 이어 계산해 불필요한 재시작 오차를 줄인다.
4. **진행·종료.** 위치를 임의 거리만큼 밀어내지 않는다. 시작 시각의 동일 근을 재소비하지 않고 서로 다른 근을 분해할 수 없는 경우, 비유한 해·시간 정체·반복 횟수 한도 초과는 오류로 전달한다. 공간/시간 허용 오차와 샷당 전환 상한은 3.5에서 근접 경계·되돌이 사례로 결정한다. 외곽 밖에는 실제 표면이 없다. 권장안은 기존 PathLeftTestTerrain을 유지하고 바깥 양의 구간만 명시적 균일 L0 참조 물성으로 계산해 개발 결과로 남기는 것이다. 재진입 시 실제 표면을 다시 적용하며 바깥 첫 접촉도 출처를 표시한다. 경계 충돌·벌타·홀 포획은 적용하지 않는다.
5. **결과·재생.** 표면·시간 범위·시작/끝 상태·물성 버전을 갖는 읽기 전용 지면 구간을 순서대로 보존한다. 충돌은 기존 Before/After에 실제 접촉 표면을 연결한다. Summary에도 적용 이력과 순변위를 남기고, Trajectory는 같은 사건열에 표시 표본을 더한다. 임의 시각은 해당 해석 구간의 지역 경과 시간으로 평가하고 공유 경계에서는 다음 구간을 선택한다. 구간 분할은 충돌 수를 늘리지 않는다. 런과 전체 변위는 시작·끝 좌표로 계산한다.

**호환과 반례.** 기존 균일 수평면·테스트 지형 생성 경로, 세 프리셋, PuttingModel과 단일 GroundMotionResult의 호출 계약을 보존한다. 4표면 레이아웃과 위치별 물성은 별도 선택 사항으로 도입한다. 전 표면 물성이 같을 때 기존 경로와 사건·상태·정지값을 비교하고, 다른 물성에서는 직선 순수 구름의 독립 검산을 사용한다. 예를 들어 첫 표면에서 경계까지 d, 초기 속력 u, 감속도 a₁이면 u² > 2a₁d일 때만 경계를 넘어간다. 경계 속력은 √(u²−2a₁d), 다음 표면의 정지 거리는 (u²−2a₁d)/(2a₂)다. 등호에서는 경계에서 병진 정지한다. 추가 반례는 왕복 교차, 타원 접선·중근, 경계선과 일치하는 궤적, 즉시 정지, 두 표면에서 연속된 서로 다른 충돌, 이탈 후 재진입이다.

네 표면 모두 같은 다섯 필드를 가진다. Fairway는 중립 비교 프로파일, Rough는 잔디 높이·밀도별 미끄러짐/구름 관측, BareGround는 토양 다짐·수분에 따른 입사/이탈 및 정지 관측, Green은 퍼팅의 초기 미끄러짐과 순수 구름 감속 관측을 우선 후보로 둔다. e·충돌 μ는 입사/이탈 속도와 스핀으로, 미끄러짐 μ는 접촉점 슬립이 사라지는 시간으로, 구름 감속도는 같은 진입 속도의 구름 거리로, 수직축 각감속도는 수직축 스핀의 시간 변화로 각각 구분해 조사한다. 네 표면의 크기 순서나 대표 수치를 전제하지 않는다.

예를 들어 외부 API의 `ShotResult.GroundMotion`을 유지하려면 그 결과가 구간 목록의 시작·끝·누적 시간과 Evaluate를 제공하도록 확장하고, 단일 물성 해석해는 각 구간 내부에서만 사용한다. 구간 전환 시 직전 상태의 수직축 스핀도 인계하므로 같은 샷에서도 남은 감쇠 시간이 달라질 수 있다. 같은 Sliding 또는 Rolling 단계가 여러 표면 조각을 가질 수 있다. 선 렌더러는 각 조각의 유효 시간 범위에서만 평가해야 하며, 경계에서 잘라낸 옛 표면의 가상 정지점은 거리·재생 결과에서 제외한다.

### 계수의 근거와 미결정 사항

| 근거 | 이번 설계에 쓰는 내용 | 추가로 확보할 자료 |
| --- | --- | --- |
| USGA의 스핀 생성 시험 | Fairway와 light rough의 발사 조건을 클럽·그루브·볼 조건과 함께 비교했다. 비교할 변수 선정에 활용한다. [USGA 보고서, Appendix A](https://www.usga.org/content/dam/usga/pdf/Equipment/USGA_interim-spin-generation_2006.pdf) | 세 라이 × 네 샷에서 잔디 높이·수분·라이 깊이, 클럽·볼·타격 조건을 기록한 반복 측정. 특히 BareGround의 직접 비교 자료 |
| 장비·탄도 측정 정의 | Club Speed/Dynamic Loft와 Ball Speed/Launch Angle/Spin Rate의 측정 시점과 단위가 다르다. 데이터 열을 이 구분에 맞춘다. [Trackman 측정 정의](https://www.trackman.com/blog/40-trackman-parameters) | 발사 직후 속력·방위·각도·스핀축, 장비 설정·정확도·측정값/추정값 구분. 아마추어 평균 및 12조합의 보정값은 미확보 |
| 지면 연구 | 그린 충돌 연구의 착지·이탈 속도와 스핀은 e·접선 충격 검토에, 수평 구름 연구는 유효 감속도의 단순화 한계 검토에 사용한다. [Biber 등](https://doi.org/10.1007/s12283-023-00442-4) · [Penner](https://doi.org/10.1139/p01-137) | 표면별 충돌 전후 선속도·스핀, 미끄러짐 종료 시각, 순수 구름 시간·거리, 수직축 스핀 감쇠를 분리 측정. 최종 거리 하나로 다섯 계수를 식별하기 어렵다. |

프로파일마다 기호·단위·적용 샷/표면·유효 범위·출처/버전·L0–L3 등급을 추적한다. 문헌·측정 정의를 확인한 범위만 참고 근거(L1)로 연결하며 초기 중립값과 비교용 차등값은 L0로 표시한다. 자료 재배포 권한도 별도로 확인한다. 기하 후보·강도 곡선·라이 상호작용·네 물성 세트·경계 수치 정책·지형 밖 처리의 최종 채택은 해당 단계의 결정 사항이다. DEC-02의 [v0.2 확정 범위](#v02-model)는 유지한다. 자체 데이터 보정(L2)과 독립 자료 검증(L3)은 v0.7에서 수행한다.

<a id="v03-implementation"></a>

## v0.3 구현 · 샷 입력과 위치별 물성

Scene은 맨땅을 활성화한 `FlatTestTerrain(true)` 한 개를 소유한다. 기존 기본 생성자는 세 표면을 유지한다. 두 레이아웃의 지형은 30 × 40 m, 지면 Y=0, 홀 (0,0,20)으로 같다. 확장 레이아웃은 Green → BareGround → Fairway → Rough 순으로 닫힌 영역을 판정한다. 맨땅은 X=[8,12], Z=[0,4]이다. 대표 지면 출발점은 Fairway (0,0,2), Rough (7,0,2), BareGround (10,0,2)이다. 확장 Mesh는 같은 코어의 삼각형 중심을 조회한다. [지형](../Assets/GolfStrategyLab/Simulation/Core/Terrain/FlatTestTerrain.cs) · [Mesh](../Assets/GolfStrategyLab/Presentation/TerrainMeshBuilder.cs)

**초기 상태.** `ShotInput.Launch()`는 선택한 라이·샷, 지면 좌표, 강도 q와 방향 φ로부터 속력·발사각·방향·초기 BallState를 만든다. q는 [0,1]이며 볼 속력은 q × 샷 기준 속력 × 라이 속력비다. 공중 샷의 각도는 기준각 + 라이 각도차, 백스핀 크기는 q × 기준 rpm × 라이 스핀비다. 세계 각속도는 (−cosφ, 0, sinφ) × rpm × 2π/60 rad/s다. φ는 +Z에서 +X 쪽으로 증가한다. Putting은 수직 속도 0, `PuttingModel.CreateInitial`의 PureRolling을 사용한다. q=0에서는 초기 운동이 없다. [샷 입력과 발사 조건](../Assets/GolfStrategyLab/Simulation/Core/ShotInput.cs) · [퍼팅](../Assets/GolfStrategyLab/Simulation/Core/PuttingModel.cs)

| 샷 | 기준 볼 속력 (m/s) | 기준각 (°) | 기준 백스핀 (rpm) |
| --- | ---: | ---: | ---: |
| Putting | 3 | 0 | 순수 구름 속도에서 계산 |
| BumpAndRun | 6 | 15 | 1000 |
| Pitch | 8 | 35 | 2400 |
| Lob | 9 | 55 | 3600 |

| 출발 라이 | 볼 속력비 | 공중 샷 각도차 (°) | 공중 샷 스핀비 |
| --- | ---: | ---: | ---: |
| Fairway | 1.00 | 0 | 1.00 |
| Rough | 0.85 | +3 | 0.70 |
| BareGround | 1.05 | −2 | 0.90 |

**표면 물성.** `surface-l0-v1`는 네 행이 모두 필요한 불변 프로파일이다. Fairway는 v0.2 비교값을 사용한다. 나머지 행은 반발과 정지 위치의 차이를 재현하기 위한 합성 조건이다. 관성모멘트·반발 종료 기준·충돌 상한·공기력·비행 간격은 [v0.2 계약](#v02-model)을 따른다. [SurfaceProfile](../Assets/GolfStrategyLab/Simulation/Core/SurfaceProfile.cs)

| 접촉 표면 | 반발 e | 충돌 μ | 미끄러짐 μ | 구름 감속도 (m/s²) | 수직축 감속도 (rad/s²) |
| --- | ---: | ---: | ---: | ---: | ---: |
| Green | 0.35 | 0.28 | 0.21 | 0.48 | 16 |
| Fairway | 0.40 | 0.30 | 0.25 | 0.60 | 20 |
| Rough | 0.27 | 0.42 | 0.34 | 1.05 | 28 |
| BareGround | 0.52 | 0.24 | 0.18 | 0.52 | 14 |

`ShotSimulator.Simulate(ShotInput, SurfaceProfile, mode)`는 시작점의 높이·실제 표면과 선택 라이의 일치를 확인한다. `SimulateOnSurfaces(BallState, …)`는 이미 생성한 상태와 표면 프로파일을 결합한다. 그린 위에서 `PuttingModel.CreateInitial`로 만든 상태도 이 경로에 전달할 수 있다. 기존 `Simulate(BallState, mode)`와 `Putt`는 균일 물성을 유지한다. `ShotResult`는 선택 입력, 발사 조건, 프로파일, 각 충돌의 표면·물성, 지면 구간의 시작·종료 상태·물성을 보존한다. Summary에도 사건 이력이 있고 Trajectory는 비행 표본과 시간별 재생을 더한다. [통합 엔진](../Assets/GolfStrategyLab/Simulation/Core/ShotSimulator.cs)

**경계 처리.** 매 충돌은 해당 좌표의 닫힌 표면을 사용한다. 지면에서는 균일 해의 미끄러짐·구름 각각에 대해 정규화 시간 u∈[0,1]의 2차 위치식을 직사각형 변과 그린 타원에 대입한다. 최대 4차 다항식의 도함수 근으로 단조 구간을 나누고 부호가 변하는 근을 최대 64회 이분한다. 열린 구간의 중점으로 실제 표면 변화를 구별하므로 접선, 모서리, 방향 반전 및 원래 표면으로의 재진입을 처리한다. 경계의 점 분류와 이동 직후 구간의 물성은 다를 수 있다. 같은 경계 재검출을 막기 위해 상수항 차이는 좌표 규모의 8 machine epsilon 이내, 구간 분할 시각은 정규화 시간 2×10⁻¹⁴ 이내를 합친다. 이 해상도보다 좁은 교차의 식별은 보장하지 않는다. [경계 탐색](../Assets/GolfStrategyLab/Simulation/Core/Terrain/GroundSurfaceCrossing.cs)

유효 교차에서 해를 자르고 같은 시각·중심·속도·각속도로 다음 해를 시작한다. 위치를 밀어내지 않는다. 정지 위치의 잔여 수직축 스핀에는 그 점의 물성을 사용한다. 계산 시도 128회 초과나 표현할 수 없는 교차 시각은 오류다. 지형 밖에서는 샷 설정의 균일 물성으로 계속 계산하고 `PathLeftTestTerrain`을 보존한다. 공중 이탈 감시는 기존 적분 표본 기준이다. Unity는 지면 구간마다 해당 해를 조회해 선과 공을 표시한다. 카메라 구도 및 재생 속도가 계산 결과를 바꾸지 않는다. [구간 계산](../Assets/GolfStrategyLab/Simulation/Core/SurfaceGroundMotion.cs) · [궤적 표시](../Assets/GolfStrategyLab/Presentation/ShotTrajectoryView.cs)

DEC-02의 v0.3 개발 기준선은 위 계산 계약과 개발 비교용 L0 값이다. 독립 .NET, Editor 및 SM-S931N/IL2CPP에서 확인한 사건·수치·기기 범위는 [최종 검증 기록](DEVELOPMENT_LOG.md#v03-baseline)에 있다. 발사 속력은 볼의 속력이고 각도는 실제 운동의 초기 방향이다. 스윙·클럽 임팩트, 실제 잔디 물성, 홀 포획 및 샷 추천은 모델 범위 밖이다. 문헌은 비교할 변수와 단순화의 한계를 제공한다. USGA의 라이별 발사 시험, 충돌 전후 운동 측정, 수평 구름 연구의 측정값을 위 표에 피팅하지 않았다. 표면·샷별 반복 실측과 독립 검증은 v0.7에 남는다. [USGA Appendix A](https://www.usga.org/content/dam/usga/pdf/Equipment/USGA_interim-spin-generation_2006.pdf) · [Biber 등의 바운스 실험](https://arxiv.org/abs/2302.02758) · [Penner의 퍼팅 연구](https://doi.org/10.1139/p01-137)

### 플랫폼 검증과 개발 진단

독립 .NET Release, Editor 및 Android IL2CPP가 같은 [검증 시나리오](../Assets/GolfStrategyLab/Tests/Android/ShotVerification.cs)를 실행한다. 기준 프리셋 3개, 대표 라이·샷 12개, 정지·이탈·혼합 충돌·미끄러짐 반전·그린 퍼팅·경계 구름 대조군을 포함해 총 25개다. Summary와 Trajectory 각각 두 번의 원본을 비교한다. 별도 300개 입력 그리드는 입력별 이탈 여부와 두 기록 모드의 사건 및 최종 상태를 검사한다. 같은 물성의 경계 구름과 균일면 구름은 동일 초기 상태를 사용한다.

비교 키는 시나리오·기록 모드·반복 번호·물리 사건이다. 충돌 전후와 지면 조각 양 끝의 시각·위치·선속도·각속도, 표면·물성·구간 순서 및 변위 벡터를 보존한다. 비교기는 누락·중복 키를 거부하고 미래 사건 수를 하나의 고정 행 수로 가정하지 않는다. 플랫폼 간 위치·변위와 선속도 벡터 차이의 노름은 각각 10⁻⁴ m, 10⁻⁴ m/s, 각속도는 10⁻³ rad/s, 시간은 10⁻⁴ s 이하가 기준이다. 등급은 L0이며 실제 공의 예측 오차는 별도 실측이 필요하다. [비교 도구](../tools/Compare-ShotVerification.ps1)

Android 개발 빌드에서 명시적 `gslVerify` 인텐트로 실행하면 앱 전용 캐시에 수치 원본을 쓰고, 프레임마다 실제 공 Transform을 같은 재생 시각의 코어 좌표와 대조한다. `surface`는 공 중심의 XZ 아래에 있는 표면이다. 공중에서 충돌이 일어났다는 의미는 `FirstContact`와 충돌 이력에 기록한다. 성능 창은 라이·샷·강도·방향 또는 기존 프리셋과 재생 상태·카메라·화면 방향별로 분리한다. 버튼 중심 좌표는 같은 Canvas의 로컬 좌표를 루트의 픽셀 영역에 대응시켜 구한다. [기기 관측기](../Assets/GolfStrategyLab/Tests/Android/AndroidDeviceCheck.cs) · [수집 명령](../README.md)

**Side 시점과 결과 카드.** `ShortGameTest`의 카메라 공간 Canvas는 렌즈 앞 0.35 m에 있다. 직교 Side 시점의 하단에서 렌즈 근처로 이어지는 외곽 관리 통로가 UI보다 먼저 깊이 버퍼에 기록돼 결과 이름을 가리는 경우가 있었다. `PracticeLandscape`는 텍스처를 쓰지 않는 통로 정점에만 UV.x = −1과 기준 고도를 기록한다. 직교 투영의 `RangeBackdrop` 표시 패스에서 렌즈 1 m 안쪽의 해당 정점은 기준 높이에서 배경으로 이어지고 표시 깊이는 최소 1 m를 확보한다. 다른 장식이 0.5 m 안으로 잘려 들어오는 조각은 표시에서 제외한다. 이 두 값은 현재 Canvas 거리에 맞춘 표시 전용 여유다. 카메라·Canvas 깊이 규약을 바꾸면 세로 Side 회귀를 다시 확인한다. [장식 Mesh](../Assets/GolfStrategyLab/Presentation/PracticeLandscape.cs) · [배경 셰이더](../Assets/GolfStrategyLab/Materials/RangeBackdrop.shader) · [화면 회귀](../Assets/GolfStrategyLab/Tests/PresentationEditMode/PracticeViewTests.cs)

**개선된 연습장의 기기 확인.** `8610549`의 Android 개발 플레이어에서 SM-S931N의 같은 재생 시각과 코어 좌표를 대조했다. Transform 오차는 float 변환된 중심까지의 거리다. UI 가림과 카메라 움직임은 화면·영상 표본으로 따로 확인한다. 결과 세대가 같고 재생 시각이 전진하거나 일시정지 상태에서 보존되는지 함께 대조한다. [기기 결과와 한계](DEVELOPMENT_LOG.md#practice-android)

설정창·참조 프리셋·회전·카메라 전환 후에는 최신 `GSL_LAYOUT`을 기다린다. 설정창 뒤에 활성 상태로 남은 버튼도 좌표 로그에 나타날 수 있어 최상위 패널의 버튼을 선택한다. 재생 중 별도 Replay와 완료 후 주 버튼의 Replay는 같은 계산 결과를 재사용한다. 300프레임 성능 창은 설정창 개폐를 별도 조건으로 나누지 않으므로 일반 화면과 비교할 때는 창을 닫은 상태에서 측정한다.

<a id="practice-presentation"></a>

## ShortGameTest 연습장 표현

**지형과 배경.** 30×40 m 계산 지형, 0.25 m 공유 격자, 네 SubMesh와 코어의 표면 조회를 보존한다. `TerrainMeshView`가 그린 중심·반경과 페어웨이·맨땅 경계를 Shader의 MaterialPropertyBlock에 전달한다. URP 셰이더가 월드 XZ에서 타원·직사각형을 평가하고 화면 미분 폭으로 경계 픽셀을 혼합한다. 그린 안쪽의 짧게 깎은 테두리와 결 방향, 페어웨이의 예초 띠, 러프의 긴 잎, 맨땅의 입자 표현이 표면을 구분한다. 물리 엔진은 계속 코어의 닫힌 경계 규약을 사용한다. [표현 연결](../Assets/GolfStrategyLab/Presentation/TerrainMeshView.cs) · [잔디 셰이더](../Assets/GolfStrategyLab/Materials/PracticeTurf.shader)

`PracticeLandscape`는 고정 시드로 지형 바깥의 관리 통로·낮은 말뚝과 로프·수목·원경 능선, Fairway/Rough 위치의 미세 잔디를 한 Mesh와 두 Material로 생성한다. 경계의 네 모서리에서 외곽 띠가 시작하고 수목 밑면은 배경 삼각형 높이에 맞춘다. 수목은 알파 컷아웃 아틀라스를 교차한 면으로 표현한다. 배경 Mesh는 컴포넌트 활성 시 생성하고 비활성 시 해제한다. 계산용 Collider가 없다. 주광 한 개와 환경광, 기존 URP의 주광 그림자, 공 아래의 작은 접촉 그림자를 쓴다. [배경 기하](../Assets/GolfStrategyLab/Presentation/PracticeLandscape.cs) · [수목·배경 셰이더](../Assets/GolfStrategyLab/Materials/RangeBackdrop.shader)

**카메라와 장비.** 기본 Player는 공 뒤에서 홀을 보는 원근 카메라다. 재생할 때 현재 시각 및 최대 0.18초 전의 기록 위치로 눈 위치를 정하고, 처음 0.95초 동안 뒤로 물러나며 구도를 조정한다. 정렬 단계에서는 조준 방향과 핀 방향의 차이, 화면 폭을 반영한다. 핀까지 남은 전방 거리가 6 m에서 1.5 m로 줄어드는 동안 핀 방향으로 돌리는 강도를 낮춰 홀을 통과해도 카메라가 뒤집히지 않게 한다. 현재 공을 UI 밖의 지정된 화면 위치에 놓고 수평선을 유지한다. Pause·시점 전환·Replay에서도 같은 시각에 같은 카메라 자세를 복원할 수 있다. Overview는 대기 시 전체 지형, 재생 시 경로와 홀을 담는다. Side는 지형 가장자리에서 궤적을 측면으로 본다. 두 직교 시점의 구도에는 자유 비행 표본과 지면 조각의 끝점·미끄러짐 극값을 사용한다. [카메라](../Assets/GolfStrategyLab/Presentation/ShortGameCamera.cs)

공 중심과 지름 0.04267 m는 코어에서 가져온다. 공의 표면 음영·딤플·하이라이트, 준비 시의 정렬 화살표, 먼 거리의 보조 링은 표시 전용이다. 공 아래에는 주광 방향으로 부드러운 그림자를 투영하고 높이에 따라 흐리게 한다. 첫 착지는 주황 원, 최종 정지는 밝은 마름모로 구분한다. 카메라의 FramingChanged가 발생하면 같은 사건의 중심을 지나는 시선 위에 표식을 놓고 투영 크기를 맞춘다. 카메라를 향한 윤곽은 Side에서도 납작해지지 않는다. 비행은 실선, 바운스와 지면 구간은 색과 간격이 다른 파선으로 표시한다. 홀은 시각적 라이너와 안쪽 명암을 갖는 원판이며, 투톤 깃대에 주름진 깃발을 단다. [공과 홀 배치](../Assets/GolfStrategyLab/Presentation/GolfLandmarksView.cs) · [구간별 궤적](../Assets/GolfStrategyLab/Presentation/ShotTrajectoryView.cs)

**모바일 조작.** Safe Area 안에서 세로는 하단, 가로는 우측의 결과 카드 영역을 공의 가시 범위에서 제외한다. 설정창은 넓은 가로 화면에서 두 열을 사용한다. 자체 제작한 [ShotDiagram](../Assets/GolfStrategyLab/Presentation/ShotDiagram.cs)은 uGUI 정점으로 출발 라이와 샷 유형을 그린 선택 아이콘이다. 실제 샷 궤적은 ShotResult에서만 가져온다. 적용 중인 항목에는 색상 외에 굵은 글씨와 밑줄을 쓴다. 설정을 열 때 재생 중인 결과를 일시정지하고, 취소 시 같은 결과가 유지된 경우에만 재개한다. Apply setup은 입력과 출발점을 바꾸며 Reference shots는 균일면 프리셋을 선택한다. 재생 진행률은 경과 시간과 총시간의 비율이고 즉시 정지의 경우 100%다. 완료 후에는 주 버튼 하나가 Replay를 맡는다. 이탈·실패 시 이전 결과 표시를 지운다. [샷 조작](../Assets/GolfStrategyLab/Presentation/ShotPlaybackControls.cs) · [화면 배치](../Assets/GolfStrategyLab/Presentation/CameraPresetControls.cs)

**에셋 출처.** Shelterbelt.png는 분기와 잎 군집으로 그린 두 수종의 1024×512 RGBA 아틀라스, TurfGrain.png는 타일형 풀잎·토양 결, PanelCorner.png는 uGUI의 9-slice 마스크다. 세 PNG, 깃발 Mesh, 배경 기하, 선택 도해와 셰이더는 이 프로젝트를 위해 직접 생성해 저장소에 수록했다. 외부 사진·모델·폰트 파일을 추가하지 않았다. 기본 구·원통, LegacyRuntime 글꼴 및 URP 셰이더 라이브러리는 설치된 Unity의 기존 참조를 사용한다. 권리 구분은 신규 아트·코드가 프로젝트 자체 제작 원본(별도 제3자 에셋 라이선스 없음), 기존 URP 템플릿이 Unity Companion License다. 이번 변경에서 프로젝트 원본에 별도 오픈 라이선스를 부여하지 않았다. [템플릿 고지](UNITY_TEMPLATE_LICENSE.md) [자체 제작 텍스처](../Assets/GolfStrategyLab/Art) · [실제 렌더링](DEVELOPMENT_LOG.md#range-review)

<a id="v04-probability"></a>

## v0.4 단일 샷의 정지 분포

### 입력과 재현 조건

[MonteCarlo](../Assets/GolfStrategyLab/Simulation/Core/MonteCarlo.cs)는 같은 Scene의 ShotSimulator, SurfaceProfile, ShotInput, VariationProfile, 부호 없는 64비트 시드와 요청 횟수를 보관한다. 지형과 라이·시작점의 일치 여부를 기존 단일 샷과 같은 경로로 검사한다. 코어 허용 범위는 1–5,000회이고 앱은 100·1,000(기본)·5,000회를 제공한다. 해당 상한은 개발용이다. 결과의 Request로 출발 위치·강도·방향, 기준 발사 상태, 실제 설정과 지형, 물성 ID, 난수·모델 버전 및 L0 등급을 추적한다. 재현 기록에는 Git 커밋과 실행 환경도 함께 남긴다.

[RandomSampler](../Assets/GolfStrategyLab/Simulation/Core/RandomSampler.cs)의 버전은 `splitmix64-polar-trunc3-v1`이다. Run마다 시드부터 새로 시작한다. SplitMix64가 64비트 정수 덧셈·곱셈을 2⁶⁴ 모듈러로 수행한다. 출력 상위 53비트를 [−1, 1)로 변환해 x와 y를 차례로 뽑는다. Marsaglia polar 방식으로 0 < s = x²+y² < 1에서 z = x√(−2 ln(s)/s)를 구한다. 두 번째 정규변량은 저장하지 않는다. |z| > 3이면 그 변수만 다시 뽑는다. ±3에 확률 질량이 쌓이지 않는다. 실제 분포는 구간 안의 표준정규 밀도를 약 0.9973002로 나눈 조건부 밀도이며 평균 0, 분산 약 0.973337, 표준편차 약 0.98658이다.

같은 입력·시드·버전·환경에서 시행 순서와 결과가 재현된다. 횟수를 늘리면 앞부분의 표본을 공유한다. 서로 다른 런타임에서는 정수열과 부동소수점 계산을 별도로 비교한다. 로그·제곱근·삼각함수, 절단과 지형 경계 근처의 반올림 때문에 플랫폼 간 결과의 비트 일치를 보증하지 않는다.

### Player Model과 물리 엔진

[PlayerModel](../Assets/GolfStrategyLab/Simulation/Core/PlayerModel.cs)은 `ShotInput.Launch()`의 라이·샷 보정 후 출력을 기준으로 사용한다. 아래 순서로 각각 독립인 z를 추출한다. 배율 k는 No variation 0, Narrow 0.5, Standard 1, Wide 2다. 모두 L0 합성 조건이며 핸디캡이나 실력 등급을 뜻하지 않는다.

| 변수 | 절단 전 폭과 시행별 적용 | 적용 범위 |
| --- | --- | --- |
| 볼 속력 | 기준 속력 × (1 + 0.10 k z) | 전 샷. 100%에서도 기준 속력을 초과할 수 있다. |
| 방위 | 기준 방위 + 3° k z | 전 샷. 코어에서는 rad로 변환한다. |
| 발사각 | 기준 발사각 + 2° k z | 공중 샷만 적용하며 0 < θ ≤ π/2를 검사한다. |
| 백스핀 | 기준 각속도 크기 × (1 + 0.15 k z) | 공중 샷만 θ와 별도로 추출한다. 방위 φ에 맞춰 (−cosφ, 0, sinφ) 축을 사용한다. 단위는 rad/s다. |

강도 0과 No variation은 기준 상태를 그대로 반환한다. 퍼팅은 두 변수만 추출하고 기존 PuttingModel의 PureRolling을 적용한다. 기준·표본 모두 [ShotInput](../Assets/GolfStrategyLab/Simulation/Core/ShotInput.cs)의 LaunchAt을 거쳐 공 중심에서 시작한다. 각 시행은 기존 SimulateOnSurfaces와 Summary로 계산한다. 지형, 충돌식, 물성, 비행 적분 간격은 [v0.3](#v03-implementation)을 따른다.

마지막 충돌에서 실제로 0 < |Jstick| ≤ μJn이면 무미끄럼 제약이 성립한다. 이때 두 충격량 갱신의 반올림 잔차로 인해 첫 지면 구간의 미끄러짐 종료 시각이 시작 시각과 같은 double로 표현될 때만 해당 잔차의 지속 시간을 0으로 둔다. 임의의 지면 입력, 마찰 한도를 초과한 충돌, 후속 지면 구간에는 이 예외를 적용하지 않는다. 충돌 직후 상태나 재비행의 스핀을 바꾸지 않는다. [재현과 회귀 대조](DEVELOPMENT_LOG.md#v04-development)

### 시행 결과와 집계

설정 오류는 첫 추출 전에 거부한다. 각 ShotTrial에는 실제 LaunchConditions와 초기 BallState, 정지 좌표, 첫 접촉·최종 표면, 수평 캐리·런·전체 변위의 크기와 상태를 보관한다. 상세 궤적은 보관하지 않는다. 샘플 또는 물리 계산의 인수·산술·실행 한도 오류는 해당 순번에 Failed로 남기고 원인과 생성 가능한 입력까지 기록한다. 성공할 때까지 다시 시도하지 않는다. 예상 밖 예외는 실행 전체의 오류로 전달한다.

- **분모**는 완료한 모든 시행이다. 정상 완료 시 요청 수 = 완료 수 = Stopped + OutsideTerrain + Failed다. 경로가 한 번이라도 지형을 벗어나면 확장 평면 종점이 있어도 이탈로 센다. OB·벌타 판정을 하지 않는다.
- **위치와 거리**는 Stopped만 사용한다. [ShotStatistics](../Assets/GolfStrategyLab/Simulation/Core/ShotStatistics.cs)가 홀까지 XZ 거리의 평균·중앙값, 캐리와 전체 수평 변위의 평균·모표준편차(해당 집합 크기 N으로 나눔)를 계산한다. 정지점이 없으면 거리 값은 null이다. 네 표면의 정지 횟수 합은 Stopped, 각 표면의 비율은 해당 횟수 / 전체 완료 수다.
- **표본 오차**는 독립 시행 가정 아래 비율 p의 근사 95% 오차폭 1.96√(p(1−p)/N)으로 비교한다. p=0.5에서 100·1,000·5,000회는 각각 약 ±9.8·3.1·1.39%p다. 극단 비율과 희소 사건에서 정규 근사를 그대로 신뢰할 수 없다. 데이터 편향이나 실제 골퍼에 대한 예측 오차는 이 범위에 포함되지 않는다.

### Unity Analysis

[ShotAnalysisPanel](../Assets/GolfStrategyLab/Presentation/ShotAnalysisPanel.cs)은 기존 uGUI와 Scene의 Simulator를 사용한다. 작업 스레드는 불변 요청과 취소 토큰, 진행 카운터만 사용한다. Unity 메인 스레드가 카운터를 읽고, 완료된 작업이 여전히 현재 요청일 때만 화면에 반영한다. 입력 변경·취소·비활성화는 진행 중인 작업과 표시 결과를 무효화한다. 단일 샷이 재생 중이었다면 시간과 결과를 보존한 채 일시정지하고, 같은 결과를 유지한 채 돌아왔을 때만 재개한다.

[StopDensityPlot](../Assets/GolfStrategyLab/Presentation/StopDensityPlot.cs)은 모든 정상 좌표를 (⌊X/0.25⌋, ⌊Z/0.25⌋)로 묶는다. 셀 안 실제 좌표 평균을 Overview에 투영하고 빈도 c에 따라 ln(c)/ln(max(2, 최대 빈도))로 색과 크기를 정한다. 화면의 Max는 해당 실행의 최대 셀 빈도다. 실행마다 색 눈금이 달라지므로 서로 다른 샷은 비율·거리와 함께 비교한다. 개별 표본의 표면 분류와 통계는 묶기 전 원본으로 계산한다. 화면 회전은 투영만 갱신한다.

### v0.4 검증용 관측과 경계 재시작

그린 타원 경계에서 실제로 표면을 바꾼 양의 길이 구간이 끝나면 그 시각은 이미 구한 근이다. 다음 해석 구간의 시작 시각이 바로 그 시각일 때만 [GroundSurfaceCrossing](../Assets/GolfStrategyLab/Simulation/Core/Terrain/GroundSurfaceCrossing.cs)은 타원 다항식의 상수항을 0으로 둔다. 좌표를 반올림해 다시 대입할 때 생기던 가짜 경계 교차를 막는다. 초기 상태나 미끄러짐 뒤의 새 구름 구간으로 이 조건을 넘기지 않는다. 나머지 근, 열린 구간의 표면 판정, 지형 좌표, 128회 한도와 시간 전진 검사는 유지한다. 무미끄럼 충돌 뒤의 표현 불가능한 시간 잔차와는 별개의 문제다.

[ProbabilityVerification](../Assets/GolfStrategyLab/Tests/Android/ProbabilityVerification.cs)은 기존 결정적 검증과 별도로 세 환경에서 같은 순서의 원본을 출력한다. 일반 플레이에는 관측기를 붙이지 않는다. 개발 APK를 `gslVerify=true`로 콜드 실행하고 `gslProbability=true`를 함께 전달할 때만 전체 확률 원본을 생성한다. 사전 검산과 대화형 성능 측정은 순서대로 분리한다. 코어 결과 형식을 유지하기 위해 경과 시간은 기록된 시작 상태로 Summary를 별도 실행하고 정지 위치·표면·변위·상태 일치를 검사한 뒤 저장한다.

| 원본 레코드 | 필드 순서 |
| --- | --- |
| R / N | 0부터 시작하는 순번, SplitMix64 16진 정수 / 절단정규 실수 |
| C | 사례 ID, 라이, 샷, 강도, 방위(°), 편차, 시드, 횟수, 모델·난수·물성 버전, 출발 X·Z |
| T | 0부터 시작하는 시행 순번, 상태, 접촉·정지 표면, 속력, 발사각·방위(rad), 초기 시간·위치·속도·각속도, 캐리·런·전체 변위 크기, 정지 XYZ, 경과 시간. 없는 값은 빈 필드다. |
| S | 완료·정상·이탈·실패 수, 이탈·실패율, Green·Fairway·Rough·BareGround 순서의 횟수와 비율, 핀 거리 평균·중앙값, 캐리 및 전체 변위의 평균과 표준편차 |

[독립 비교기](../tools/compare_probability.py)는 Python 표준 라이브러리로 정수열·정규 표본을 다시 생성하고 개별 T 레코드에서 S를 재집계한다. 정수열과 순번·상태·표면·횟수는 정확히 같아야 한다. 플랫폼 간 절대 허용 오차는 각도 10⁻¹⁰ rad, 정규 표본 10⁻¹⁰, 위치·변위 및 거리 통계 10⁻⁴ m, 속도 10⁻⁴ m/s, 각속도 10⁻³ rad/s, 시간 10⁻⁴ s다. 벡터는 차의 유클리드 노름을 사용한다. 같은 파일 안의 독립 거리 통계 검산 기준은 10⁻¹⁰ m다. 표면 비율의 분모, null 처리와 반복·접두 표본 일치도 검사한다.

기기 진단은 추적 카메라와 Canvas 갱신이 끝난 프레임에서 최상단 레이캐스트가 가리키는 활성 컨트롤만 좌표로 보고한다. 시드 편집 중에는 숫자 키보드가 아래 입력 칸을 가릴 수 있어 기존 제목에 허용된 숫자를 표시하고 앱 버튼 좌표 보고를 보류한다. Analysis의 대기·입력·계산·완료·설정창을 단일 샷 창과 구분하고 요청 ID, 실제 프로파일, 시행 수, 시드, 방향과 강도를 연결한다.

작업 스레드 예약부터 실행 시작까지, Run 내부 계산과 집계, 요청부터 분포를 그린 프레임 끝까지를 분리한다. 마지막 값에는 앱의 UI 갱신이 포함된다. 손가락 입력과 물리 패널 표시 사이의 지연은 별도 측정 대상이다. `GSL_JOB end`는 취소 여부와 실제 완료 수를 기록한다. `GSL_DISPLAY`는 여전히 유효한 결과에서만 셀 수·빈도 합·최대 빈도·화면 밖 셀 수를 기록한다. [실행 절차](../README.md#reproducing-the-probability-checks)

## 모듈 책임

| 모듈 | 입력과 책임 | 출력 |
| --- | --- | --- |
| Terrain Engine(지형) | 코스와 위치로부터 물리·스코어 계산에 필요한 표면, 라이, 그린 및 홀 정보를 제공한다. | 위치별 지형 상태 |
| Player Model(플레이어) | 선택한 샷과 플레이어 조건에 따른 수행 특성 및 편차를 표현한다. | 샷 조건과 오차 모델 |
| Probability Engine(확률) | 시드와 오차 모델을 사용해 시행별 샷 조건을 표본 추출하고 반복 결과를 집계한다. | 개별 시행 조건, 위치·타수별 빈도 |
| Physics Engine(물리) | 시행별 샷 조건과 지형으로부터 비행, 착지, 바운스, 구름을 계산한다. | 궤적, 캐리, 바운스, 런, 종료 위치 |
| Scoring Engine(스코어) | 샷 종료 상태로 홀아웃·후속 퍼팅·재어프로치를 구분하고 후속 결과를 반영한다. | 시행별 종료 상태와 누적 타수 |
| Strategy Analysis(전략 분석) | 같은 출발 상황에서 선택한 전략들의 위치·타수 분포를 비교한다. | 전략별 기대 타수, 위험·보상과 해설에 쓸 비교 근거 |

Unity URP는 코어가 반환한 궤적과 정지 지점을 3D 장면에 표시한다. 카메라 이동이나 애니메이션 재생 속도가 계산 결과를 바꾸지 않아야 한다. 위 구분은 책임 경계이며 클래스, 어셈블리, 저장 포맷의 상세 구조는 구현 단계에서 결정한다.

## 한 상황을 비교하는 흐름

1. Challenge에서 출발 위치, 라이, 홀 위치와 플레이어 조건을 고정하고 비교할 샷을 선택한다(GSL-F01, GSL-F02).
2. Probability Engine은 Player Model의 편차를 바탕으로 한 시행의 샷 조건을 정한다. Physics Engine은 Terrain Engine을 조회하며 해당 샷의 궤적과 종료 위치를 계산한다(GSL-F04, GSL-F05).
3. Scoring Engine은 첫 샷을 한 타로 센다. 홀에 들어갔으면 해당 타수로 끝내고, 그렇지 않으면 종료 위치에 맞는 후속 퍼팅 또는 재어프로치의 타수를 더한다. 후속 샷을 모델링하는 상세 방식은 DEC-04에서 정한다(GSL-F06).
4. 첫 샷의 정지 지점 분포와 홀아웃까지의 타수 분포를 별도로 집계한다. 모든 시행이 종료됐다면 타수별 확률은 해당 타수로 끝난 시행 수를 전체 시행 수로 나눈 값이다. 기대 타수는 타수와 그 확률의 곱을 합한 값이다. 종료하지 못한 시행을 홀아웃으로 집계하면 안 된다(GSL-F07).
5. Strategy Analysis는 같은 조건에서 전략별 분포를 비교한다. Unity는 개별 궤적, 반복 시도의 분포, 후속 타수 및 해설을 연결해 보여 준다(GSL-F03, GSL-F08, GSL-F09).

## 데이터 근거와 재현성

| 등급 | 해석 및 표시 기준 |
| --- | --- |
| L0 · 개발용 가정값 | 구현과 동작 검토에 사용한다. 이 값으로 생성한 분포는 가정에 따른 시뮬레이션 예측으로 표시한다. |
| L1 · 참고 자료 기반 | 공개 연구 등 참고 자료의 출처와 적용 조건을 기록한다. |
| L2 · 실측 보정 | 자체 실측 등 보정에 사용한 자료, 대상 집단과 조건을 기록한다. |
| L3 · 독립 검증 | 보정에 쓰지 않은 독립 데이터로 검증한 항목, 조건과 오차를 기록한다. |

공개 연구, 자체 실측, 사용자 데이터는 권한과 품질을 확인하며 단계적으로 도입한다. 등급은 근거가 있는 항목과 조건에만 적용한다. 예를 들어 캐리 보정만 끝났다면 후속 퍼팅 확률까지 실측 보정된 것으로 표시할 수 없다. 개발자 개인의 골프 경험은 초기 검토에 활용하며 전체 골퍼의 통계로 일반화하지 않는다(GSL-Q04, GSL-Q05).

재현 시에는 상황·샷·플레이어 입력, 난수 시드, 시행 횟수, 모델·데이터 버전, 실행 환경을 함께 기록한다(GSL-Q02). 단일 샷 궤적, 동일 시드 반복, 후속 타수 집계를 각각 검사한 뒤 Unity에서 같은 결과가 표시되는지 확인한다. 물리식, 확률 분포, 데이터 및 허용 오차는 [미정 사항](REQUIREMENTS.md)에서 추적한다.

## 기술 스택과 용도

| 영역 | 계획한 기술과 역할 |
| --- | --- |
| 앱과 그래픽 | 초기 개발 기준은 Unity 6.6 Editor `6000.6.11f1`과 Universal 3D(URP)다. Unity 6.7 LTS 출시 이후 에셋 임포트, 패키지, 컴파일과 테스트 호환성을 검토한 뒤 전환 여부를 결정한다. Blender로 3D 에셋을 제작한다. |
| 계산과 분석 | 독립 라이브러리는 `netstandard2.1`, 테스트 실행기는 `net10.0`을 대상으로 한다. 루트 `global.json`은 독립 빌드·테스트용 SDK를 선택한다. Unity의 스크립트 컴파일러와 플레이어 런타임은 Editor가 관리한다. Python, NumPy, SciPy, Jupyter는 향후 오프라인 모델 탐색과 보정에 사용한다. |
| 데이터 교환 | JSON과 CSV로 조건, 파라미터 또는 측정값을 교환한다. 상세 스키마는 데이터 항목 확정 후 정한다. |
| 검증과 형상 관리 | NUnit으로 코어를, Unity Test Framework로 Unity 연동을 검증한다. Git과 GitHub로 변경 이력을 관리한다. |
