# 글로벌·공식 저장소 호환성 조사

## 어획 축하음의 System 재생 계약 개발본 (2026-12-12)

- 경로: 공개 Dalamud 서비스의 기존 채팅 SE1~16/Windows WAV 경로와 달리 `NativeTrophySoundPlayer`에 `SoundManager.PlaySystemSound(string,float,uint,uint,bool,SoundVolumeCategory)`를 격리했다. [KR 고정 소스](https://github.com/ottermandias/FFXIVClientStructs/blob/a4ca471dab04374a13821aaaba1fdf953dd19322/FFXIVClientStructs/FFXIV/Client/Sound/SoundManager.cs)·[글로벌 고정 소스](https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Sound/SoundManager.cs)(MIT)와 설치 DLL의 시그니처·문자열 오버로드/생성 함수 포인터·StaticAddressPointers.ppInstance를 대조했다. 자체 시그니처/오프셋·외부 구현 코드·라이브러리를 추가하지 않았다. SoundManager는 Framework.Setup 시 초기화되는 기존 게임 소유 서비스이며 Framework 스레드에서 현재 해석 주소로만 접근한다.
- 실행 계약: Framework 스레드·현재 캐릭터 세션/복원과 요청 신선도를 확인하고, 실행 중 ClientStructs의 ppInstance와 PlaySystemSound 주소가 해석되었는지 검사한다. MasterVolume/ActiveVolume의 유한0~1과 Disabled를 확인하며 실패에는 이 소리만 중단한다. 원본 음원은 공개 IDataManager로 한 번 준비해 System bus4/Normal/루프 없음·지속1000~2100ms·선택 번호 범위를 검사한다. KR/글로벌 모두 Sound63/67/79가1788/1902/1997ms로 일치한다. 게임 파일은 참고만 하며 제품에 복제/내장하지 않는다.
- 재생/수명: PlaySystemSound에 게임 음원 경로·Sound 번호·fadeIn0·autoRelease=true를 전달한다. volumeCategory의 BypassVolumeRules는 플레이어/파티/타인별 감쇠 규칙을 우회하는 값이며 System bus의 게임 음량/음소거를 변경하는 옵션이 아니다. 터주왕0.9/터주0.75의 상대 음량을 사용한다. 반환 SoundData는 null 여부만 확인하고 저장/역참조/임의 해제하지 않으며 게임이 자체 종료한다. 전역 소리 정지·음량 설정 변경·키 입력/게임 기술·HTTP는 없다. 실패 코드와 처리 완료는 가청 성공을 뜻하지 않는다.
- 검사/한계: KR/글로벌 직접 Debug와 사용 멤버389개 대조에서 Breaking0/Uncovered0이다. SoundManager의 사용하지 않는 멤버2개 차이와 기존 UI 루트 크기 Review3은 기능 계약에 사용하지 않는다. 개발 음색 확인용으로 vgmstream r2168(`d9875b1fff307e4759dfb85e49e3d5e6fb196f7c`, ISC/번들 코덱 별도 라이선스)을 `.cache`에서만 사용했으나 설치 SCD의 현재 audio format26을 디코딩하지 못해 실제 청음을 확인하지 못했다. [도구 고정 릴리스](https://github.com/vgmstream/vgmstream/releases/tag/r2168)·[라이선스](https://github.com/vgmstream/vgmstream/blob/d9875b1fff307e4759dfb85e49e3d5e6fb196f7c/COPYING), URL/해시/가공 범위는 `.cache/trophy-effects-audit/decoder-source.json`이다. 도구/코덱/게임 음원은 제품 의존성이나 배포 산출물에 포함하지 않는다. 이후 사용자는 개발본에서 소리가 들렸고 A를 선호한다고 보고했다. 이 대표 가청을 System 음량0/음소거·모든 환경 확인으로 확대하지 않으며 나머지는 [확인 순서](../alerts/SPAWN-ALERTS.md#연출-선택과-시스템-효과음-개발본-2026-12-12)에 따라 대기다.

## KR 어획 배너 월드 필터 보완 (2026-12-13)

- 배포 전 재점검: 사용자 추가 요청으로 실제 공개0.10.7.1 DLL의 Initialize/OnLog IL과 현재 KR/글로벌 시트를 다시 대조했다. IsPublic=false가 월드 추가를 건너뛰고 미포함 홈월드가 큐잉 전 반환되는 경로를 확인했다. 고정0.10.7.2 ZIP 추출 DLL에서도 IsPublic 호출1→0·이름 있는 World/플레이어/홈월드 검사의 유지와 원본 해시를 확인했다. 결과는 .cache/release-0.10.7.2/world-filter-recheck.json이다. 사용자 요청으로0.10.7.2를 배포해 실제 어획 복구는 두 사용자가 함께 확인한다. [배포 근거](../releases/RELEASE-0.10.7.2.md).

- 사용자 보고: 공개0.10.7.1 배포 후 붉은꼬리 좀비를 낚은 지인 본인과 주변 관측자 모두 전체 설정에서 배너가 나오지 않았고 미리보기는 정상이었다. 사용자는 자신이 직접 낚은 것은 아니었다고 정정했다.
- 원인: 어획 수신이 World.IsPublic=true인 홈월드만 허용했다. 설치 KR/글로벌 World 시트에서 카벙클2075·초코보2076·모그리2077·톤베리2078·펜리르2080은 모두 이름이 있으나 IsPublic=false다. 이 조건은 KR의 정상 플레이어 로그를 관계/전체 판정 전에 버린다. 미리보기는 수신 필터를 거치지 않아 증상을 드러내지 않는다.
- 수정: 월드 ID의0초과/ushort 범위와 이름 있는 World 행을 확인하고 IsPublic 조건을 제거한다. 검증된3512/3559/Item·수량, SourceEntity.IsPlayer·이름/홈월드, Framework 스레드/세션/지역/신선도는 유지한다. 본인은 현재 IPlayerState의 이름+홈월드, 타인은 유일한 현재 IPlayerCharacter의 이름+홈월드와 교차 일치해야 하며 전체도 이 확인을 우회하지 않는다. 세계 ID 목록/오프셋·새 후크/소스 추측은 추가하지 않는다.
- 근거: .cache/trophy-runtime-audit/Program.cs·observed-worlds.json. 이름 있는 World는 KR564/글로벌581개, IsPublic은 양쪽87개였으며 KR5개는 모두 제외됐다. 해당 어종은 양쪽에 대응하는 일반 Item24206/FishParameter661이며 내장 등급은 Big다. ILogMessage의 ParameterCount/SourceEntity/IsPlayer/HomeWorldId와 Framework 스레드 getter는 KR/글로벌 설치 IL에서 대조했다. 공개 API/게임 접근은 추가하지 않았다.
- 검사: KR 별도→글로벌 별도→KR 정규 Debug 경고0/오류0·한영1,282키/인자 일치. 테스트는 명시 요청이 없어 추가/실행하지 않았다. 수정 후 실제 어획·주변/본인·관계/중복·저장 실기는 대기이며 공개 ZIP은 변경하지 않았다.

## 주변 어획과 관계 판정 개발본 (2026-12-12)

- 환경: KR 게임2026.11.25·Dalamud15.0.4.1 (`2e0b09cf575863eff977bcc8eed44303886f1449`), 글로벌 게임2026.11.03·Dalamud15.0.4.0 (`12e318c1936e449e5883faa61214eb2ced478349`). 설치 DLL 양쪽의 LogMessage/LogMessageEntity·Character/PlayerCharacter getter와 ChatGui.UpdateDetour의 IL을 대조했다. 어획3512/3559는 양쪽 시트에서 source 인물과 Item 매개변수0을 공유하고,3559는 매개변수3에 수량을 전달한다. 기존 `FishingLogBindings`의 Item 결합·수량num4 계약을 그대로 사용한다.29개 로그×5언어 검사에서 유효145/145·이전 기준선 변경0이다.
- API: `ILogMessage.SourceEntity`의 IsPlayer·Name·HomeWorldId, `TryGetIntParameter`, `IObjectTable`의 `IPlayerCharacter.Name/HomeWorld/StatusFlags`만 사용한다. 이름+홈월드의 유일한 현재 플레이어를 확인한 뒤 PartyMember/Friend를 선택한다. 관계 플래그 하나를 어획 성공으로 간주하지 않으며 성공은 검증된 어획 로그만 근거로 삼는다. 당시에는 공개 World 시트의 공개/이름이 있는 월드 ID와 카탈로그의 유일한 일반 터주 Item을 교차 확인했다. 이 IsPublic 제한은 위2026-12-13 보완에서 제거했다. source나 객체가 불명확하면 해당 알림을 버린다. 전체는 로드된 주변 객체+수신 로그 범위이며 지역 전체를 수집하는 기능이 아니다.
- 소스/라이선스: [Dalamud Character 고정 소스](https://github.com/goatcorp/Dalamud/blob/12e318c1936e449e5883faa61214eb2ced478349/Dalamud/Game/ClientState/Objects/Types/Character.cs)와 [라이선스](https://github.com/goatcorp/Dalamud/blob/12e318c1936e449e5883faa61214eb2ced478349/LICENSE)(AGPLv3)를 API 의미 확인에 사용했다. 내부 관계 읽기는 [KR ClientStructs](https://github.com/ottermandias/FFXIVClientStructs/blob/a4ca471dab04374a13821aaaba1fdf953dd19322/FFXIVClientStructs/FFXIV/Client/Game/Character/Character.cs)·[글로벌 ClientStructs](https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Character/Character.cs)의 같은 선언과 설치 DLL 양쪽의 생성 getter IL을 대조했다. IsPartyMember/IsFriend는 실행 중 ClientStructs가 제공하는 RelationFlags getter이며 플러그인은 공개 StatusFlags만 소비한다. 외부 구현 코드/게임 문장/새 오프셋·시그니처/라이브러리를 도입하거나 복제하지 않았다.
- 스레드/수명: 설치 ChatGui.UpdateDetour는 LogMessageQueue의 아직 보지 않은 항목만 콜백으로 전달하고 original Update 전에 빌린 wrapper 포인터를 비운다. 기존 API 문서의 콜백 수명을 지켜 문자열/정수/UTC만 복사한다. 콜백은 공개 IsInFrameworkUpdateThread(실제 bound-thread 검사)를 확인하며, 객체/관계 읽기는 Framework.Update 안에서만 수행한다. 포인터/객체 wrapper를 저장하지 않고 Draw에서는 게임 객체·시트·예측을 조회하지 않는다. 새 직접 네이티브 접근/후크/게임 실행/서버 송신은 없다.
- 실패/검사: 계약이 어긋난 로그만 제외하며 한 ID만 유효하면 Partial이다. 수명·신원·세션·지역·자료 불일치는 해당 어획을 폐기하고 본인 기록/수동 수집 상태는 유지한다. 양쪽 Debug·리소스 검사와 사용 멤버380개 Breaking0/Uncovered0을 확인했고, Review3은 기존 UI 루트 크기 차이다. 실제 주변 로그 수신·본인/관계별 필터·인게임 렌더/저장/재로드는 [확인 순서](../alerts/SPAWN-ALERTS.md#터주-어획-배너-개발본-2026-12-12)에 따라 모두 대기다.

## 도감 agent 종료 계약 조사 (2026-12-10)

- 사용자는 한 번 자동 동기화된 직후 재시도하면 실패하고, 수동 도감 열기도 첫 입력에는 반응하지 않다가 두 번째 입력에 표시된다고 설명했다. 단순 대기 시간보다 화면 숨김과 agent 활성 상태의 불일치를 확인할 필요가 있는 재현 패턴이다. 실제 활성 값은 아직 수집하지 않았으므로 원인 확정으로 기록하지 않는다.
- 설치 KR ClientStructs `a4ca471dab04374a13821aaaba1fdf953dd19322`와 글로벌 `80cb4a7b7e11a6702e2eb8839afd301a918c638e`의 AgentFishGuide.Hide/IsAgentActive 메타데이터·IL과 각각의 vtable 함수 포인터를 읽었다. HideAddon은 상속 AgentInterface의 별도 member function, Hide는 실행 중 agent vtable의 종료 경로다. [KR 고정 AgentInterface](https://github.com/ottermandias/FFXIVClientStructs/blob/a4ca471dab04374a13821aaaba1fdf953dd19322/FFXIVClientStructs/FFXIV/Client/UI/Agent/AgentInterface.cs)·[글로벌 고정 AgentInterface](https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/Agent/AgentInterface.cs)의 공개 선언도 대조했다. MIT 소스의 API 조사이며 코드·오프셋·시그니처를 복사하지 않는다.
- 적용 계약: Framework에서 공개 IGameGui로 현재 agent를 다시 획득하고, ClientStructs가 노출한 현재 vtable의 Hide/IsAgentActive 함수 포인터를 확인한다. 활성 여부는 공개 AgentInterfacePtr.IsAgentActive로 복사하고, 정상 종료는 도감 미표시와 agent 비활성 둘 다 관찰해야 한다. 이미 보이는 사용자 도감은 보존하며 숨겨진 활성 agent만 열기 전 정리 대상으로 삼는다. 무효 계약은 자동 도감 처리만 중단하고 수집 백업/수동 상태와 다른 기능은 유지한다. 게임 입력·필드 직접 쓰기·정적 슬롯 숫자는 사용하지 않는다.

## 이동 방지 3모드·도감 동기화 계약 (개발본 2026-12-09)

- 현재 설치는 KR 게임2026.11.25/Dalamud15.0.4.1·ClientStructs `a4ca471dab04374a13821aaaba1fdf953dd19322`, 글로벌 게임2026.11.03/Dalamud15.0.4.0·ClientStructs `80cb4a7b7e11a6702e2eb8839afd301a918c638e`다. 아래 초기 환경/과거 대표 확인과 구분한다.
- 이동 방지는 기존 CancelByPlayerMovement 후크/주소·스레드·현재 캐릭터/직업·handler/vtable 대조를 유지한다. 전체 모드는1/2/4/5/6/7/8/9/10/12, 시전 중만은1/5/6/9/10/12를 허용하며0/3/11은 통과한다. 대기 상태의 Fishing 조건 해제만으로 전체 방지를 풀지 않고 검증한 현재 단계로 판단한다. 후크는 실제 낚시 조건 또는 검증된 낚싯대 상태에서 준비한다. 이동 입력·명령/기술 실행을 추가하지 않는다. enum 값과 CancelByPlayerMovement는 [KR 고정 소스](https://github.com/ottermandias/FFXIVClientStructs/blob/a4ca471dab04374a13821aaaba1fdf953dd19322/FFXIVClientStructs/FFXIV/Client/Game/Event/FishingEventHandler.cs)·[글로벌 고정 소스](https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Event/FishingEventHandler.cs)와 설치 DLL 메타데이터/IL을 대조했다.
- 공개 IGameGui에는 해당 도감 닫기 API가 없어 기존 agent 획득과 ClientStructs HideAddon을 결합한다. AgentFishGuide의 Mode/SelectedItemId/상속 AddonId는 [KR](https://github.com/ottermandias/FFXIVClientStructs/blob/a4ca471dab04374a13821aaaba1fdf953dd19322/FFXIVClientStructs/FFXIV/Client/UI/Agent/AgentFishGuide.cs)·[글로벌](https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/Agent/AgentFishGuide.cs), HideAddon은 [KR AgentInterface](https://github.com/ottermandias/FFXIVClientStructs/blob/a4ca471dab04374a13821aaaba1fdf953dd19322/FFXIVClientStructs/FFXIV/Client/UI/Agent/AgentInterface.cs)·[글로벌 AgentInterface](https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/Agent/AgentInterface.cs)와 양쪽 설치 IL에서 확인했다. Framework 유효 수명의 agent/addon 소유·같은 요청의 새 전체 표본·주소 해석을 검사하고, 실패는 동기화/자동 닫기만 중단한다. 고정 오프셋·자체 시그니처·UI 콜백/입력 생성은 없다.
- 외부 소스는 FFXIVClientStructs의 [MIT 라이선스](https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/LICENSE)를 확인한 API 조사이며 원문/구조체/시그니처를 제품에 복사하지 않았다. 현재 실행 배포판의 공개 멤버만 참조한다.
- 메타데이터 대조 `.cache/remaining-features-native.json`:95타입·사용 멤버352개·Breaking0·UncoveredTypes0, Review3은 기존 UIModule/RaptureAtkModule/AtkModule 크기 차이다. 낚시·도감 사용 멤버의 시그니처/IL 차이는 없다. 로그 계약은 KR/글로벌4언어 각각29/29·기준선145개 변경0이다. 자료 참조3,412개 실패0이며 Action/Status 기준선 Review4개는 밑밥763/4104 추가를 직접 시트 대조한 것이다. 전역 해시/빌드 가드는 추가하지 않았다.
- 실기 대기: 전체 방지에서 시전 전 대기/회수·결과 처리가 유지되고 ‘중단’으로 끝낼 수 있는지, 시전 중만은 대기/회수에서 원래 이동 취소가 되는지, 방지 안 함·재로드/모드 전환·이전 설정/백업 이행을 KR/글로벌에서 확인한다. 도감 절차는 [동기화 기록](../collection/GUIDE-SNAPSHOT.md#메인-열기-시-도감-자동-동기화-개발본-2026-12-09)을 따른다. 구조/빌드 검사는 실제 게임 확인을 대신하지 않는다.
- 이번 네 기능 공통 검사: 글로벌 별도→KR 별도→KR 정규 Debug 직접 빌드 경고0/오류0, 한영1,223키/형식 인자·문서·diff 검사 통과. 테스트 추가/실행·게임 실기·패키징/푸시/배포는 하지 않았다. 정규 DLL은 [HANDOFF](../../SESSION-HANDOFF.md#환경과-경로)의 경로를 따른다.

기록일: 2026-11-04. [글로벌 지원·공식 저장소 계획](../../product/GLOBAL-AND-OFFICIAL-REPO.md)의 P0·P1 근거다. 모든 조사는 오프라인 메타데이터·시트 읽기와 공개 목록 1회 조회만 했다. 게임 실행, 플러그인 로드, 코드·허용 목록 변경은 없다. 산출물은 `.cache/global-compat-2026-11-04/`(Git 제외)에 있다.

## 대상 환경

| 항목 | KR | 글로벌 |
|---|---|---|
| 게임 빌드 | 2026.10.06.0000.0000 | 2026.10.16.0000.0000 |
| Dalamud | wasdcxz 15.0.3.9 (`0bbbf4f5`) | goatcorp 15.0.3.9 (`30509c3b`) |
| FFXIVClientStructs | 7.57.0.9415 | 7.57.0.9414 |

dal4kr 15.0.3.9는 DuckbillTweak 조사 캐시의 고정 Release.zip 추출본을 사용했다. 이 Dalamud.dll의 SHA256 `0E5FBEF4…EBA6`은 현재 `15.0.3.9-dal4kr` 프로필과 같다.

## P0: KR 배포판의 공식 저장소 사용

- 세 배포판(글로벌, wasdcxz, dal4kr)의 `PluginRepository.CreateMainRepo`는 모두 `https://kamori.goats.dev/Plugin/PluginMaster`를 사용한다. KR 배포판도 공식 저장소를 그대로 받는다.
- Mono.Cecil로 다음 IL을 비교했다. 세 배포판 모두 동일하다.
  - `PluginManager.IsManifestEligible`
  - `PluginManager.DetectAvailablePluginUpdates`
  - `LocalPlugin.get_IsOutdated`
  - `ExposedPlugin.get_IsOutdated`
  - `get_EffectiveVersion` 2종
- 따라서 KR 사용자는 글로벌 사용자와 같은 기준으로 공식 플러그인을 받는다. 다른 공식 플러그인이 KR에서 별도 대응 없이 동작한다는 사용자 관찰과 일치한다.
- 판정 규칙(소스 [PluginManager.cs](https://github.com/goatcorp/Dalamud/blob/master/Dalamud/Plugin/Internal/PluginManager.cs)와 IL로 확인):
  - 목록 노출: 매니페스트의 API가 현재 API−1 이상이고 `ApplicableVersion`이 게임 버전보다 낮지 않을 때.
  - 업데이트 제공: 후보 API가 현재 API와 같을 때만.
  - 로드 차단(구버전 판정): 설치본 API가 현재 API보다 낮을 때.
- 공식 PluginMaster 조회 결과(2026-11-04, SHA256 `758D6D25…3EB9`):
  - 500개 항목, InternalName 500개가 모두 고유하다. 플러그인마다 stable 항목 하나와 선택적인 testing 필드만 있고, 지역별·API별 사본은 없다.
  - API 분포: 15=412, 14=21, 13=11, 12=12, 11=3, 10=6, 9=18, 8=13, 7=4.
  - `ApplicableVersion`은 500개 모두 `any`다.

### 결론과 영향

1. **공식 빌드 하나가 KR과 글로벌을 함께 담당한다.** 두 환경에서 로드되는 단일 산출물이 필요하며, 지역별 빌드나 분기는 둘 수 없다.
2. **API 전환기에는 한쪽이 멈춘다.** 글로벌이 API를 올리고 KR 배포판이 아직 따라오지 않았을 때 새 API로 배포하면, KR에서는 업데이트가 제공되지 않는다. 이미 설치된 이전 버전은 KR의 API와 같으므로 계속 로드된다. 이는 모든 공식 플러그인이 KR에서 겪는 같은 제약이며, 현재 KR과 글로벌은 모두 API 15다.
3. **참조 멤버가 양쪽에 모두 있어야 한다.** 공식 CI는 글로벌 최신 참조로 빌드한다. 글로벌 ClientStructs에만 있는 멤버를 쓰면 KR에서 해당 메서드 실행 시 실패한다. KR 참조 빌드를 개발 검사로 유지해야 한다.
4. **게임 자료는 지역 간 패치 차이를 견뎌야 한다.** 실행 중인 클라이언트 시트에 없는 행은 숨기는 방식이 필요하다(P2).

## P1: 낚시 로그 계약의 언어 의존성

대상은 `FishingLogContracts`의 LogMessage 28개다. 임시 도구(`.cache/global-compat-2026-11-04/logaudit/`)로 KR 한국어와 글로벌 영어·일본어·독일어·프랑스어 시트의 `ToMacroString()`을 읽었다.

| 언어 | 현재 SHA256 지문 일치 |
|---|---|
| 한국어 (KR) | 28/28 |
| 영어 | 0/28 |
| 일본어 | 0/28 |
| 독일어 | 0/28 |
| 프랑스어 | 0/28 |

- 현재 방식대로라면 **글로벌에서는 모든 로그 계약이 거부되어 타이머·기록·생미끼·낚시터 판정이 동작하지 않는다.**
- 매크로에서 매개변수와 시트의 결합(`sheet`/`ennoun`/`denoun`/`frnoun(시트, …, lnumN)`)만 뽑아 비교했다.
  - **27/28은 5개 언어에서 결합이 같다.** 예: 1110·1115·1130·3513은 `PlaceName:lnum1`, 3512는 `Item:lnum1`과 수치 `lnum2·lnum3`, 5557은 `Item:lnum1+Item:lnum2`.
  - 1121(생미끼 재투척)은 영어 문장만 물고기 이름을 표시하지 않아 결합이 비어 있다. 나머지 4개 언어는 `Item:lnum1`이다.
  - 로그 매개변수는 서버가 보내는 값이며, 문장이 그 값을 표시하지 않아도 매개변수는 그대로 존재한다. 따라서 결합이 비어 있는 것은 충돌이 아니다.
- 결합이 없는 13개 ID는 문장으로 의미를 확인할 근거가 없다. 언어 무관 방식에서는 ID 자체를 계약으로 삼게 된다.
  - 해당 ID: 1111·1112·1113·1116·1117·1119·1120·1127·1129·3511·3527·5559·5584.
  - 현재 KR 지문보다 검증이 약해지는 지점이며, 재설계안에서 판단한다.

### 재설계 후보 (미승인)

- 정확한 문장 지문 대신 ID별 **기대 결합 집합**을 둔다.
- 현재 클라이언트 언어 행에서 발견한 결합이 기대 집합의 부분집합이고, 같은 `lnumN`이 다른 시트에 결합되지 않으면 허용한다.
- 행이 없거나 결합이 충돌하면 해당 ID만 거부한다.
- 문장 수정·번역 차이로는 차단되지 않는다. 반대로 결합 없는 ID의 의미 변경은 문장으로 감지할 수 없다.

## P1 구현 1단계: 로그 결합 계약 (2026-11-04)

사용자가 13개 ID에 대해 B안(실행 중에는 ID만 확인하고, 패치 때 개발 점검)을 승인했다. 이에 따라 KR 문장 SHA256 지문을 결합 계약으로 교체했다.

- **코드**
  - 판정: `Core/Fishing/FishingLogBindings.cs`에 기대 결합 28개, 결합 추출, 판정(Valid/Missing/Conflict)을 두었다.
  - 적용: Plugin `FishingLogContracts.Validate`는 실행 중인 클라이언트 언어 시트로 판정하고, 거부 요약을 반환한다.
  - 진단: 타이머 진단을 `timer/v6`으로 올리고 `ContractMode=ParameterBindings; RejectedContracts=<id:상태,…|none>`을 추가했다.
  - 바꾸지 않은 것: 판정 순서, 본인·Phase 조건, 네이티브 가드, 설정·기록 형식.
- **점검 도구**: `FishingDataImport --log-contracts`. 같은 Core 판정으로 여러 클라이언트와 언어를 검사하고, 해시 기준선과 비교해 문장이 바뀐 행을 `Review`로 표시한다.
- **도구 실행 결과**: 5개 언어 모두 **Valid 28/28**이다. 기준선 자기 비교는 140행 중 변경 0이다.

  | 클라이언트 | 언어 | 결과 |
  |---|---|---|
  | KR 2026.10.06 | 한국어 | 28/28 |
  | 글로벌 2026.10.16 | 영어 | 28/28 |
  | 글로벌 2026.10.16 | 일본어 | 28/28 |
  | 글로벌 2026.10.16 | 독일어 | 28/28 |
  | 글로벌 2026.10.16 | 프랑스어 | 28/28 |

- **기준선**: [`reports/log-contracts-2026-11-04.json`](reports/log-contracts-2026-11-04.json). 빌드, 언어, ID, 상태, 결합, 매크로 SHA256만 담았고 게임 문장 원문은 넣지 않았다.
- **빌드**: 모두 경고 0, 오류 0이다.
  - 플러그인: KR 참조 별도 빌드 → 글로벌 참조 별도 빌드 → KR 참조 정규 Debug 순서로 빌드했다.
  - 데이터 도구도 같은 결과다.
  - 한영 1,257키 검사를 통과했다.
  - 테스트 추가·실행은 하지 않았다.
- **미확인**
  - 인게임 확인: KR에서 기존 타이머·기록이 그대로인지, 진단이 `Contracts=28/28; RejectedContracts=none`인지 확인해야 한다.
  - 글로벌에서는 네이티브 전역 가드(3단계 전)가 아직 남아 있어 타이머가 동작하지 않는다.

## P1 구현 2·3단계: 오프셋·상한 제거와 전역 가드 제거 (2026-11-04)

- **미끼 화면**: `UIModule + 0xD2690`(RaptureAtkModule) 하드코딩 오프셋을 ClientStructs의 `AtkStage.Instance()`로 바꿨다.
  - KR·글로벌 FFCS 모두 같은 `StaticAddress` 시그니처(`48 8B 05 ?? ?? ?? ?? 4C 8B 40 18 45 8B 40 18`)를 갖는다.
  - 해석에 실패해 null이 되면 Unavailable로 처리한다.
- **수집 비트**: 상한 상수 `1522`를 실행 중 값으로 바꿨다.
  - 상한은 로드된 ClientStructs의 `CaughtFishBitArray.BitCount`(1522)와 `CaughtFish` 버퍼(191바이트, 마지막 비트 1527) 중 작은 값이다.
  - 비트는 버퍼 span에서 직접 읽는다. 순서는 `BitArray.Get` IL(`byte[id/8] & 1<<(id%8)`)과 같다.
  - `Get`은 `index == BitCount`를 허용하므로, 기존 1522 포함 범위를 유지한다.
- **전역 가드 제거**: `NativeRuntimeProfiles`(해시 5조합)와 `NativeRuntimeCompatibility`를 삭제했다. 보고 전용 `NativeEnvironment`를 추가했다.
- **기능별 독립 판정**: 각 기능은 다음 조건만 본다. 미끼 수량과 버프는 네이티브 상태와 분리됐다.

  | 기능 | 판정 조건 |
  |---|---|
  | 수집 | PlayerState 주소 |
  | 도감 열기 | 수집 주소 + `OpenForItemId` 함수 포인터 |
  | 낚시 상태 | 주소와 값 범위 |
  | 미끼 UI·찾기 | 형태 검사 |
  | SE | `PlaySoundEffect` 함수 포인터 |
  | 미끼 수량·버프 | 공개 API |

- **안내와 진단**
  - 쓰지 않게 된 문구 7개를 삭제했다: `NativeCompatible`, `NativeWrongProcess`, `NativeGameMismatch`, `NativeDllMismatch`, `NativeCheckFailed`, `NativeRuntimeUnsupported`, `BaitStockUnsupported`. 한영 키는 1,250개가 됐다.
  - 도감 배너 문구(`NativeFeaturesBlocked`)는 "수집 연동 또는 도감 바로 열기 불가 + 사유"로 좁혔다.
  - 진단 형식을 올렸다: `fish-guide-native/v4`, `collection/v5`. `NativeEnvironment: Game=…; ClientLanguage=…; Dalamud=버전/MVID; FFXIVClientStructs=…; InteropGenerator.Runtime=…; NativeGate=None; FishBitLimit=…`를 기록한다.
- **빌드**: 모두 경고 0, 오류 0이다.
  - 플러그인: KR 참조 별도 → 글로벌 참조 별도 → 최소 15.0.3.6 참조 Release → KR 정규 Debug.
  - 데이터 도구, 한영 리소스 검사도 통과했다.
  - 테스트 추가·실행은 하지 않았다.
- **미확인**: KR·글로벌 인게임 동작 전체. 수집, 도감 열기, 타이머·기록, 미끼 찾기, SE, 버프·미끼 수량 순으로 확인한다.

### 글로벌 인게임 대표 확인 (2026-11-04, 사용자 보고)

- **환경:** 글로벌 영어 클라이언트 2026.10.16, goatcorp Dalamud 15.0.3.9. 로드한 DLL은 `.cache/global-contract-build-global/DuckbillFisher.dll`(글로벌 참조 Debug, 커밋 `05da679`)이다.
- **확인됨**
  - 조건·예측 자료가 표시된다("데이터는 잘 됨").
  - 어류도감 연동이 동작한다.
  - 새 어종을 낚으면 수첩을 다시 열지 않아도 바로 갱신된다("이제 낚으면 바로 갱신됨").
  - 캐스팅 타이머가 동작한다("타이머도 잘 됨").
- **추가 확인:** 이어서 남은 항목도 확인했다("글로벌 서버 전부 잘 됨"). 대상은 미끼 찾기·페이지 표식, 선택 효과음, 인내·직감 버프와 미끼 수량이다.
- **KR 회귀 확인(사용자 보고 "한국 서버 잘 되는듯", 2026-11-04):** 가드 제거 이후 개발본(정규 Debug)을 KR에서 대표 확인했고 이상 보고는 없다. 세부 항목별 결과는 따로 보고되지 않았다.
- **미확인**
  - 글로벌: 첫 실행 기본 언어(새 설정이 필요함).
  - KR: 항목별 세부 결과. 전수 확인으로 확대하지 않는다.
  - 0f7e493 이후 문구·현지 시간·정렬 변경의 화면 표시.
  - 이 보고를 모든 기능·언어·어종에 대한 전수 확인으로 확대하지 않는다.

### 도감 등록 메시지 1114 보완 (2026-11-04)

- **사용자 보고(글로벌):** 수첩 연동은 되지만, 새 어종을 낚아도 낚시 수첩을 다시 열어야 갱신됐다.
- **원인:** `FishCollectionObserver`가 도감 등록 메시지 1114를 **KR 문장과 완전히 같은지**로 판정하고 있었다. 1단계에서 타이머 로그 28개만 바꾸고 이 메시지를 놓쳤다. 글로벌에서는 계약이 거부돼, 실시간 등록 반영(`RegistrationContract`)이 꺼져 있었다.
- **수정:** 1114를 공용 결합 계약에 `Item:lnum1`로 추가했다. 수집 관찰기도 같은 판정을 쓴다.
  - 코드에 남은 한글 문자열 비교는 없다(전체 검색으로 확인).
- **대조:** 5개 언어 모두 Valid **29/29**이고, 1114는 모든 언어에서 `Item:lnum1`이다. KR 문장은 기존 하드코딩 문자열과 똑같아 KR 동작은 그대로다. 기준선을 145행으로 갱신했다(해시만).
- **빌드:** KR, 글로벌, 최소 Release, 정규 Debug 모두 경고 0, 오류 0이다.
- **미확인:** 글로벌에서 새 어종을 낚았을 때 수첩을 열지 않아도 수집됨으로 바뀌는지.

## P2 자료 적용 범위 (2026-11-04)

- **발견:** 사용자가 글로벌(영어 클라이언트)에서 처음 실기했을 때, 모든 어종이 "Bait/Time·weather: unconfirmed, No forecast"로 표시됐다.
  - 원인: `FishCatalog`가 **게임 빌드 문자열이 자료 빌드(2026.10.06)와 같을 때만** 조건 자료를 연결했다. 글로벌 2026.10.16에서는 자료 전체가 끊겼다.
  - 같은 조건 때문에 추천, 출현 알림, 현재 낚시터 알림, 주거 구역 확장팩 보정도 꺼졌다.
  - KR도 작은 핫픽스로 빌드 문자열만 바뀌면 같은 증상이 생기는 구조였다.
- **근거:** `FishingDataImport --data-references`로 `fishing.kr.v2.json`이 참조하는 모든 ID를 KR·글로벌 시트에서 비교했다.
  - **참조 3,398개 전부 일치, 실패 0**이다.

    | 대상 | 참조 수 | 비교한 사실 |
    |---|---|---|
    | 아이템 | 1,554 | 분류, 아이콘 |
    | FishParameter | 1,258 | 아이템, 도감 포함, 먼바다 |
    | 낚시터 | 302 | 지역, 지명, 좌표, 반경, 어종 목록, 날씨 확률표 ID |
    | 날씨 확률표 | 62 | 날씨와 확률 |
    | 날씨 | 19 | — |
    | 작살 | 203 | — |

  - 아이템↔FishParameter 짝 1,258개도 양쪽 모두 일치한다.
  - 원본 자료(FFX|V Fish Tracker)는 원래 글로벌 ID 기준이다.
- **변경:** 빌드 문자열 비교를 없앴다. 이제 조건 자료가 유효하면 모든 클라이언트에 적용한다.
  - 기존 행 단위 검사는 유지한다: FishParameter↔Item 일치, 낚시터 어종 목록 포함 또는 FishParameter 낚시터 일치.
  - 주거 구역 확장팩 보정(641→2, 979→4)은 시트 ExVersion이 0일 때만 적용한다. KR·글로벌 모두 0임을 확인했다.
  - 진단에서 `buildMatch`를 `datasetBuild/clientBuild/conditionsApplied`로 바꿨다(`catalog/v10`, `summary/v11`).
- **기본 UI 언어:** 첫 실행 기본값이 한국어로 고정돼 있었다(사용자 보고).
  - 이제 KR 클라이언트(실행 중 `ClientLanguage` 이름이 `Korean`)이거나 Dalamud UI 언어가 `ko`일 때만 한국어, 그 밖에는 영어다.
  - 글로벌 Dalamud에는 `ClientLanguage.Korean`이 없다(Japanese/English/German/French만 있음). KR 배포판은 값 4를 추가한다.
  - 이미 저장된 언어 선택은 바뀌지 않는다.
- **빌드:** 모두 경고 0, 오류 0이다. KR 별도 → 글로벌 → 최소 15.0.3.6 Release → KR 정규 Debug, 데이터 도구 순으로 빌드했다. 한영 1,250키 검사를 통과했다. 테스트 추가·실행은 하지 않았다.
- **미확인:** 글로벌에서 조건, 예측, 지도, 추천이 실제로 표시되는지. 새 설정으로 첫 실행했을 때 영어로 시작하는지.

## 지역·환경 의존 코드 전수 검수 (2026-11-04)

사용자 요청으로 P3 전에 Core·Plugin 소스 전체를 다섯 범주로 검색하고 검토했다. 개발 도구는 별도로 표시했다.

| 범주 | 결과 |
|---|---|
| A. 표시 문자열 판정 | 남은 위험 없음. 한글 문자열 비교는 1114 하나였고 수정했다. 남은 문자열 비교는 게임 내부 addon 이름("Bait"), 사용자 검색(OrdinalIgnoreCase), 관리 파일 경로뿐이다 |
| B. 하드코딩 게임 ID·수치 | 실패 시 해당 기능만 꺼지는 구조다. 아래 패치 감시 대상에 정리했다 |
| C. 문화권 의존 처리 | 위험 없음. 숫자 파싱은 InvariantCulture, 저장은 System.Text.Json, 진단은 Invariant 형식이다 |
| D. 지역·시간대 | 수정 후보 2건: 변경 내역 날짜의 KST 고정, 이름 정렬의 한국어 규칙 고정 |
| E. 빌드·경로 고정 | 남은 위험 없음. 남은 빌드 비교는 내장 조건·등급 자료 사이의 짝 검사뿐이다 |

### 수정 후보

| 위험 | 위치 | 내용 | 영향 |
|---|---|---|---|
| 중 | `Strings.resx`/`.ko.resx` `DataSourceInfo` | 영어 "Names, spots, and maps come from the KR client.", 한국어 "한섭 이름·낚시터·지도는…" | 글로벌에서 사실과 다른 안내 |
| 중 | `UI/ChangelogWindow.cs:195` | 게시 시각을 `ToOffset(+9)`로 고정. 2026-10-20 사용자 지시로 정한 KST 표시다 | 글로벌 사용자에게 한국 시간으로 보임 |
| 중 | `DuckbillFisher.Plugin.csproj` Description·Tags, README | "FFXIV Korea", "Korean client only" | P3에서 처리 예정 |
| 하 | `FishListPanel.cs:19`, `CompactFishObserver.cs:19` | 이름 정렬이 `ko-KR` 규칙 고정 | 영어·독일어·프랑스어·일본어 이름 순서가 그 언어의 정렬 관례와 다를 수 있음 |
| 하 | `Strings.*` `CastingProbeIntro` | 개발자 도구 안내가 "KR casting observation" | 개발자 모드에서만 보임 |
| 하(개발) | `FishingDatasetReader.cs:49` `region == "KR"`, `FishingDataImport` 가져오기의 `Language.Korean`·KR 빌드 요구 | 자료 재생성은 KR 클라이언트 전제 | 실행 중 영향 없음. 글로벌 신규 어종 자료를 만들 때(P2) 필요 |

### 수정 결과 (2026-11-04)

사용자가 게시 시각의 현지 시간 표시(1번)를 선택했다. 이에 따라 P3 대상을 뺀 수정 후보를 모두 반영했다.

- **`DataSourceInfo`**: "your game client" / "현재 게임 클라이언트"로 바꿨다.
- **게시 시각**: `ToLocalTime()`으로 바꾸고, 문구를 "(local time)" / "(현지 시간)"으로 했다. DISTRIBUTION의 표시 규칙도 고쳤다.
- **이름 정렬**: `ClientNameOrder`로 바꿨다. 클라이언트 언어(ja/en/de/fr, KR은 실행 중 enum 이름 `Korean`)의 문화권을 쓰며, 목록과 간이 목록에 적용했다.
- **`CastingProbeIntro`**: 지역 표현을 뺐다.
- **고정 시트 ID**
  - `FishingGameIds`로 모았다: PlaceName 950, 미끼 분류 33, 주거 641/979 보정.
  - FishingDataImport가 이 파일을 링크해 `--data-references`로 점검한다.
  - 참조는 **3,410개**(자료 3,398 + 고정 ID 12)이고, KR·글로벌 실패 0이다.
  - 범주별 digest 기준선 [`reports/data-references-2026-11-04.json`](reports/data-references-2026-11-04.json)을 추가했다. 자기 비교 결과는 24범주 중 변경 0이다.
- **빌드**: KR, 글로벌, 최소 Release, 정규 Debug, 데이터 도구 모두 경고 0, 오류 0이다. 한영 1,250키 검사를 통과했다.
- **남은 것**: 설명·태그·README(P3), 자료 재생성 도구의 KR 전제(P2).
- **미확인**: 인게임 표시. 데이터 출처 문구, 업데이트 내역 시각, 글로벌 이름 정렬 순서를 확인해야 한다.

### 패치 감시 대상 (실패 시 해당 기능만 꺼짐)

| 대상 | 값 | 실행 중 보호 | 패치 때 확인 |
|---|---|---|---|
| 시트 ID | 어부 18, 상태 850/568/3972/3973, 액션 4105/37594/37595, PlaceName 950, 미끼 분류 33, 주거 641/979 | 없음(의미가 바뀌면 표시가 잘못될 수 있음) | `--data-references`(FishingGameIds 링크, digest 기준선) |
| 로그 ID 29개 | 결합 계약 | 결합 충돌 시 해당 ID 거부 | `--log-contracts` |
| 미끼 UI 형태 | 노드 17~41(1005, 44×48), 페이지 노드 6~14(1010)·15/45, AtkValues 8개·[6] 벡터, 페이지당 25·5열, 노드 수 42~64 | 형태가 다르면 UnsupportedShape, 미끼 찾기만 꺼짐 | 인게임 미끼 찾기 |
| 낚시 상태 의미 | Phase 0~12(1·2·4·5·6·12 사용), 미끼 플래그 0x10/0x20, 보관 생미끼 −1~2 | 범위 밖이면 InvalidState | 인게임 시전 1회 |
| 효과음 | SE 1~16 | 범위 검사 | 미리 듣기 |

## P2 사전 확인: 고정 ID와 시트 규모

| ID | KR | 글로벌(영어) |
|---|---|---|
| ClassJob 18 | 어부 | fisher |
| Status 850 / 568 | 월척 확률 증가 / 어부의 직감 | Angler's Fortune / Fisher's Intuition |
| Status 3972 / 3973 | 대형 / 소형 물고기 확률 증가 | Ambitious Lure / Modest Lure |
| Action 4105 / 37594 / 37595 | 물고기의 눈 / 거대한 루어 / 소박한 루어 | Fish Eyes / Ambitious Lure / Modest Lure |
| PlaceName 950 | 미지의 낚시터 | Undiscovered Fishing Hole |
| ItemUICategory 33 | 낚시용 미끼 | Fishing Tackle |

시트 행 수도 같다.

| 시트 | 행 수 |
|---|---|
| FishParameter | 2,512 (Item 연결 2,467) |
| FishingSpot | 576 |
| LogMessage | 11,701 |

같은 7.57 단계라는 정황이다. 다만 조건, 날씨 비율, 좌표의 전체 대조는 P2에서 별도로 한다.

## 함께 확인한 dal4kr 15.0.3.9 구조 대조 (0.6.0.1 근거 보완)

`compare-native-runtime.ps1`로 49개 타입을 비교했다. 이 구조 대조는 0.6.0.1 배포 당시 Fisher 기준으로는 기록되지 않았다.

| 비교 | 결과 |
|---|---|
| dal4kr 15.0.3.7 → dal4kr 15.0.3.9 | 48/49 동일. `ChatHandlers.PrintWelcomeMessage` IL만 다름 |
| wasdcxz 15.0.3.9 → dal4kr 15.0.3.9 | 46/49 동일. `PrintWelcomeMessage`, `CompiledUrlRegex`, `RaptureAtkModule.ChangeUiMode`, `AtkUnitBase.UnsubscribeAtkArrayData`의 IL·특성만 다름 |

필드, 오프셋, 크기, 시그니처는 모두 같다. 달라진 메서드는 Fisher 소스에서 호출하지 않는다.

## 패치 점검 도구: 사용 멤버 기준 판정 (2026-11-04)

재설계안 6절에 따라 `compare-native-runtime.ps1`을 바꿨다. 예전에는 비교 타입 안의 어떤 차이든 실패로 처리했다. 이제는 Fisher가 실제로 쓰는 멤버를 찾아 Breaking·Review·Warning으로 나눈다. 판정 기준은 [WORKFLOW](../../development/WORKFLOW.md#검사와-진단)에 있다.

- 사용 멤버는 플러그인 IL의 참조와 그 멤버가 비교 타입 안에서 다시 부르는 멤버다. 인터페이스 메서드는 구현 메서드까지 포함한다. 정규 Debug DLL 기준 194개다.
- 처음 실행할 때 비교 목록 밖에서 쓰는 `Matrix2x2`(미끼 화면의 노드 배율)를 찾았다. 이를 목록에 추가해 50개 타입이 됐다.
- 검사 방식 확인: 임시 사본에서 `AtkStage.Instance()`의 이름을 바꾸자 Breaking 1건으로 실패했다.

| 비교 | 결과 |
|---|---|
| KR(wasdcxz) 15.0.3.9 → 글로벌 15.0.3.9 | Breaking 0 · Review 3 · Warning 82. Review는 `UIModule`·`RaptureAtkModule`·`AtkModule`의 크기가 16바이트씩 커진 것뿐이다. 예전 방식으로는 5개 타입 차이로 실패했다 |
| `.cache/compat-15.0.3.7` → `.cache/compat-15.0.3.9` | 50/50 동일 |
| `.cache/compat-15.0.3.6` → `.cache/compat-15.0.3.9` | Breaking 0 · Review 0 · Warning 1 |

Review의 크기 차이가 난 세 타입은 Fisher 소스가 직접 쓰지 않는다. 비교 목록에만 남아 있는 타입이다. 인게임 확인은 위 [대표 확인](#글로벌-인게임-대표-확인-2026-11-04-사용자-보고)에 있다.

## 먼바다 항로·기항지·남은 시간 정적 조사 (2026-11-06)

먼바다 Beta의 현재 목적지·일정·해역 남은 시간을 메인에서 제공할 수 있는지 조사했다. **설치 DLL 메타데이터/IL과 고정 소스를 읽은 결과이며, 게임 메모리 읽기·새 기능 구현·빌드·테스트·승선 실기는 하지 않았다.**

- 공개 `IClientState`/`IDutyState`를 먼저 대조했다. 지역/콘텐츠/시작·종료 정보는 있으나 확인한 두 인터페이스에 먼바다 항로/기항지/해역 남은 시간의 직접 멤버는 없다. 정적 항로/기항지 순서/기항 시간대는 기존 `FishCatalog.LoadOceanSpots`의 실행 클라이언트 `IKDRoute`/`IKDSpot` 시트를 재사용할 수 있다. 실제 출항편 순환과 UTC 계산은 별도 자료·게임 편성표 대조가 필요하다.
- KR wasdcxz15.0.3.9의 ClientStructs7.57.0.9415(revision `479ea936b7ecbf6436c16941ece9c9ee83cba494`)와 글로벌15.0.3.9의7.57.0.9414(`dd57986b8287e7c6ed9c27198f8c76cb04a81dfe`)를 직접 대조했다. 두 `InstanceContentOceanFishing`의 크기·아래 후보 필드의 타입/배치, 상태 enum, `EventFramework.GetInstanceContentOceanFishing` IL이 같았다. 버전/revision은 조사 식별자이며 허용 목록이나 실행 가드로 도입하지 않는다. 로컬 근거는 `.cache/ocean-state-review/contract-summary.json`과 `members.json`이다.

| 후보 멤버 | 소스에서 설명하는 의미와 남은 확인 |
|---|---|
| `CurrentRoute` | `IKDRoute` 행 ID. 시트 존재·현재 콘텐츠/기항지와 교차 일치 필요 |
| `CurrentZone` | 기항지0~2. 항로의 실제 기항지와 대조 필요 |
| `Status` | WaitingForPlayers/SwitchingZone/Fishing/NewZone/Finished. 대기·이동·낚시·종료 전이와 게임 표시 대조 필요 |
| `Duration` / `TimeOffset` / `ContentTimeLeft` | 소스의 해역 남은 시간 후보는 `ContentTimeLeft - TimeOffset`. 이동 중에는 독립적으로 감소하다 보정될 수 있다는 주석이 있어 낚시 단계에서만 유효성/범위/UI를 확인해야 한다. 귀항 시각으로 해석하지 않는다 |
| `SpectralCurrentActive` | 일반/환해류 기본 미끼 안내 전환 후보. 환해류 자체의 남은 시간을 제공하는 값은 아니다 |

- 실행 중에는 배포 ClientStructs가 해석한 `EventFramework.Instance`/해당 함수 주소를 확인하고, `GetInstanceContentOceanFishing()`의 콘텐츠 종류/널 검사를 거친 경로만 후보로 삼는다. 자체 시그니처·하드코딩 오프셋을 추가하지 않는다. 값의 범위만으로 잘못된 포인터를 안전하게 만든다고 가정하지 않는다.
- 향후 읽기는 Framework 유효 수명 안에서 수행하고 관리 값만 UI에 전달한다. 승선/하선·콘텐츠/캐릭터 전환·재로드·오래된 표본을 분리하며 실패는 이 관찰만 Unknown으로 두는 계약이 필요하다. 이동/대기/종료에는 지난 해역 카운트다운을 유지하지 않는다. 현재 상태가 미확인이면 시각표만으로 승선편을 정하지 않는다.
- KR [구조 소스](https://github.com/aers/FFXIVClientStructs/blob/479ea936b7ecbf6436c16941ece9c9ee83cba494/FFXIVClientStructs/FFXIV/Client/Game/InstanceContent/InstanceContentOceanFishing.cs)·[EventFramework](https://github.com/aers/FFXIVClientStructs/blob/479ea936b7ecbf6436c16941ece9c9ee83cba494/FFXIVClientStructs/FFXIV/Client/Game/Event/EventFramework.cs), 글로벌 [구조 소스](https://github.com/aers/FFXIVClientStructs/blob/dd57986b8287e7c6ed9c27198f8c76cb04a81dfe/FFXIVClientStructs/FFXIV/Client/Game/InstanceContent/InstanceContentOceanFishing.cs)·[EventFramework](https://github.com/aers/FFXIVClientStructs/blob/dd57986b8287e7c6ed9c27198f8c76cb04a81dfe/FFXIVClientStructs/FFXIV/Client/Game/Event/EventFramework.cs)를 각각 직접 읽었다. 배포 DLL의 informational revision과 소스를 대응했고 소스 링크만으로 런타임을 확인했다고 확대하지 않는다.
- 독립 사용 사례로 DistantSeas 고정 `4242f47e5b2c2ffa0bea8f94696f94c0db2fb18a`의 [NormalStateTracker](https://github.com/NotNite/DistantSeas/blob/4242f47e5b2c2ffa0bea8f94696f94c0db2fb18a/DistantSeas/Fishing/NormalStateTracker.cs)에서 같은 항로/기항지/남은 시간 후보를 Framework에서 읽는 것을 확인했다. AGPL-3.0 코드는 복제/도입하지 않았으며 그 플러그인의 동작을 DuckbillFisher 검증으로 대신하지 않는다. 원본의 게임 UI 숨김·다른 기능도 도입하지 않는다.

## 먼바다 Beta 개발본 구현 (2026-11-06)

- 사용자 승인한 메인 시안 범위로 `OceanFishingPanel`·`OceanFishing`·`NativeOceanFishingReader`와 Core `OceanSchedule`을 추가했다. 순환표·기항지·이름은 실행 클라이언트 IKD 시트, 기본 미끼는 [별도52행 사실 자료](../../development/DATA-SOURCES.md#먼바다-beta-기본-안내와-일정-2026-11-06)를 사용한다. 게임 조작·장착 미끼 변경·HTTP·일반 먼바다 시전/어획/직감 추적은 추가하지 않았다. 공개0.8.0.0과 구분하는 개발본이다.
- `IClientState`/`IDutyState`에 항로/해역 타이머가 없는 기존 조사에 따라 ClientStructs의 접근자를 사용했다. Framework에서만 캐릭터의 로드/ContentId를 대조하고, 현재 Territory가 IKDRoute의 콘텐츠 Territory에 속할 때만 이벤트 루트/`GetInstanceContentDirector` 함수 포인터의 주소 해석을 검사한다. `GetInstanceContentOceanFishing`이 콘텐츠 종류를 확인한 뒤 반환한 포인터만 해당 콜백 안에서 읽는다. route ID→시트, director ContentId→ContentFinderCondition.Content, territory, zone0~2/status0~4를 교차 검사한다. 자체 시그니처·오프셋·모듈 해시 가드는 없다.
- 낚시 단계에서만 Duration420·유한한 전체 시간0~3600초·`ContentTimeLeft-TimeOffset`0~420초를 검사해 해역 시간을 제공한다. 시간만 무효이면 항로/기항지는 유지하고 시간만 미확인이다. 낚시 이외에는 지난 해역 시간을 표시하지 않는다. 이동/도착의 zone값을 다음 기항지로 해석하지 않는다. 현재 환해류 표시는 낚시 단계에서만 사용한다. 수치 범위 검사는 포인터 유효성을 대신하지 않으며 기존 접근자의 현재 객체 수명에 의존한다.
- Framework200ms 표본을 관리 레코드로 복사하고 화면에서는 단조 시계로 경과를 차감한다.3초 이상 된 표본·캐릭터 세션 불일치·지역 이동에는 Unknown을 표시한다. 닫힌 탭은 관찰을 멈추며 재접속/캐릭터 전환으로 과거 표본이 현재 값이 되지 않는다. 일정 미리보기 선택은 관찰 결과와 별개다. Dispose에서 Framework 구독을 해제한다. 원시 포인터·이름으로 상태 판정·try/catch에 의존한 접근은 없다.
- 추가 확인: KR/글로벌 설치 시트21항로/13해역/144쌍 편성표가 같은 ID/순서를 가리킨다.52행의 대상/미끼와 일반·환해류 FishingSpot 연결을 양쪽 시트에서 대조했다. 두 원저자144회 편성표를 게임 표에 대응해 UTC 위상40을 확인했다. 자료 조회/대조는 제품 테스트가 아니다. 클라이언트의 최신 날짜/모듈 revision은 위 정적 조사의 환경을 그대로 사용했다.
- KR 별도→글로벌 별도→KR 정규 Debug 빌드 모두 경고0/오류0, 한영 리소스1,077키 일치. 사용 멤버 대조는279개, Breaking0/Uncovered0, 기존 UI 계층 크기 Review3·미사용 멤버 Warnings82다. 새 Ocean/Instance/Content 타입과 실제 사용 멤버에서 차이는 없었다. 이후 자료 상태/미끼 분류 검사를 보완해 재빌드했으며 새 네이티브 멤버 참조는 추가하지 않았다. 로컬 보고서는 `.cache/ocean-beta-research/native-comparison.json`이다. 테스트·게임 실기·패키징·원격 게시를 하지 않았다.

### 대표 실기 순서와 기대 결과

1. 정규 개발 DLL을 로드하고 메인 `먼바다 · Beta`에서 NPC 편성표의 현재/다음 남색·홍옥 항로, 접수 시작/종료 시각과3기항지·시간대를 대조한다. 다른 편을 선택하면 미리보기/준비 미끼만 바뀌어야 한다.
2. 직접 승선해 낚시 시작 뒤 실제 목적지·현재/다음 해역·게임 해역 타이머를 대조한다. 일반 해역/환해류 전환에서 추천 미끼만 바뀌며 사용자가 직접 미끼를 선택해야 한다. 소지 미끼의 찾기 요청 후 게임 미끼 UI를 직접 열면 기존 페이지/칸 강조가 나와야 한다.
3. 해역 이동에는 ‘이동 중’과 전체 항로만 남고 이전 카운트다운/추천은 사라져야 한다. 다음 해역에서 낚시 상태가 확인되면 현재 위치/시간/미끼가 다시 나타나야 한다. 하선하면 승선 정보가 사라지고 일정으로 돌아와야 한다.
4. 메인 닫기/재열기·다른 탭·언어 전환·재로그인/언로드로 오래된 승선 정보나 중복 구독이 남지 않아야 한다. 실패하면 개발자 모드 → 먼바다 → ‘먼바다 진단’의 짧은 `ocean-beta/v1`만 복사한다. 주소·캐릭터 식별자는 포함하지 않는다.

위 인게임 확인은 전부 대기다. 기존0.8.0.0 직감/수량 실기 확인 대기를 대체하지 않는다.

## 미확인 범위

### 먼바다 조건 후보 (개발본 2026-11-06)

- 기존 어종 보기에 전체/조건 후보 체크를 추가했다. 원저자 CSV260개 해역 소속 행을 양쪽 설치 FishingSpot.Item 슬롯과 대조했고 불일치0이다. Junior Jinbei는 일반/환해류 양쪽 슬롯을 유지한다. 자료/관찰 미확인은 후보에서 제외하지 않으며 직감 활성의 대상·미끼/장비·특수 어획표는 확정하지 않는다. [출처/범위](../../development/DATA-SOURCES.md#필요한-어종-보완과-먼바다-조건-2026-11-06).
- 공개 서비스 IClientState/IDutyState에는 현재 날씨를 제공하는 멤버가 없다. Framework에서 기존 승선 캐릭터/콘텐츠/항로/지역 검사를 통과한 낚시 단계에만 ClientStructs `WeatherManager.StaticAddressPointers.pInstance`·`MemberFunctionPointers.GetCurrentWeather`의 주소 해석을 확인하고 접근자를 호출한다. 엔진 싱글턴을 콜백 안에서만 사용하며 포인터/게임 객체를 보관하지 않는다.0/미해석 주소/시트에 없는 날씨는 해당 조건만 Unknown이고 항로/타이머/목록은 유지한다. 임의 오프셋/자체 시그니처/원격 접근은 없다.
- KR 설치 ClientStructs `479ea936b7ecbf6436c16941ece9c9ee83cba494`와 글로벌 `dd57986b8287e7c6ed9c27198f8c76cb04a81dfe`의 메타데이터/IL을 대조했다. 각각 [KR 소스](https://github.com/ottermandias/FFXIVClientStructs/blob/479ea936b7ecbf6436c16941ece9c9ee83cba494/FFXIVClientStructs/FFXIV/Client/Game/WeatherManager.cs)·[글로벌 소스](https://github.com/aers/FFXIVClientStructs/blob/dd57986b8287e7c6ed9c27198f8c76cb04a81dfe/FFXIVClientStructs/FFXIV/Client/Game/WeatherManager.cs)의 접근자/정적 주소·함수 포인터 결합이 같다. 네이티브 인게임 날씨 의미 대조는 아직 대기이며 구조 일치만으로 완료 처리하지 않는다.
- 직감은 같은 Framework 콜백에서 공개 LocalPlayer.StatusList의568번/남은 시간 유한값을 관리 bool?로 복사한다. 없음은 제외 근거, 읽기 실패는 Unknown이다. 활성 상태만으로 일반/환해류 전환 뒤 대상이 같다고 추론하지 않는다. 관찰은200ms·세션 대조·3초 만료·이동/종료 비우기·소비자별 활성/Dispose 해제를 유지한다. 일반 먼바다 시전·어획 추적은 여전히 미지원이다.
- 진단을 `ocean-beta/v2`로 올리고 조건 자료 준비/행 수·날씨 상태 코드/ID·시간대·직감 관찰·전체/후보/미확인 수를 추가했다. 사용 멤버284개·Breaking0/Uncovered0이다. 기존 UI 계층 크기 Review3·미사용 멤버 Warning82는 이번 새 멤버 차이가 아니다. 보고서는 로컬 `.cache/four-task-review/native-comparison.json`이다.
- **실기 대기:** 사용자가 KR 확인 가능하다고 답했다. 같은 최종 DLL로 일반→환해류→다음 해역→하선, 전체/조건 후보와 수집 숨김 조합, 날씨 표시/직감 부재, 목록만 열기/재로그인 때 과거 상태 비우기를 확인한다. 직감이 생기면 해당 희귀 어종은 ‘조건 미확인’으로 남아야 한다. 실패 시 진단의 `ocean-beta/v2`만 요청한다. 글로벌은 빌드/시트/IL 대조만이며 이번 승선 실기를 완료하지 않았다.

- 글로벌 인게임 동작: 개발본 대표 확인은 마쳤다. 공개판으로 배포한 뒤의 확인은 아직이다.
- 최신 공식 CI(Plogon)의 빌드 결과.
- API 전환 시 KR 설치본의 실제 화면 표시.
- 결합 없는 13개 ID의 지역 간 의미 동일성은 문장으로 확인할 수 없다.

## 미발견 낚시터 클릭→지도 개발본 (2026-11-15)

- 사용자 요청: 게임 낚시 수첩의 미발견 일반 낚시터를 왼쪽 클릭하면 해당 지도에 핀을 요청한다. 발견한 낚시터에는 추가 동작을 하지 않는다. `FishingNoteMapService`/`NativeFishingNoteReader`를 추가하고 기존 공개 `IGameGui.OpenMapWithMapLink`를 재사용했다. 수첩 내용·해금 비트·선택을 쓰거나 게임 콜백/입력을 발생시키지 않는다. 작살·단순 열기/선택 이동·우클릭은 지원 동작에서 제외한다. 공개0.9.0.0 게시본과 구분한다.
- 이번 설치 파일 재확인: 양쪽 게임2026.11.03.0000.0000, KR Dalamud15.0.3.9/ClientStructs7.57.0.9831(revision `7b9966e7b400998a7ef03ac67cc0e3771a9be8e1`), 글로벌15.0.4.0/7.57.0.9480(`80cb4a7b7e11a6702e2eb8839afd301a918c638e`). SDK·lock·제품 버전은 바꾸지 않았다. 조사 식별자를 실행 가드로 사용하지 않는다.
- 공개 AddonLifecycle의 `PreReceiveEvent`/`ListItemClick`/EventParam1을 관찰한다. 설치된 양쪽 FishingNoteBook.uld는40노드이며 낚시터 트리는 노드13/리소스1025/TreeList다. 게임 실행 파일을 오프라인으로 읽어 이 트리의 이벤트35/매개변수1 등록과 원래 수첩 처리 분기를 확인했다. 클릭 payload의 트리 항목/렌더러가 현재 소유 트리의 항목과 같을 때만 읽는다. 포인터는 해당 Framework 스레드/콜백 밖으로 보관하지 않는다.
- 양쪽 실행 파일의 수첩 행 생성·클릭 처리·캐시 행 구성은 주소를 제외한 명령 비교에서 같았다. 행의 UIntValues3개는 `(전체 행 순번<<8)|행 종류`, `(지역 내 PlaceName<<16)|지역 내 순번`, 상태 비트다. 지역 제목의 두 번째 값 하위16비트는 지도 ID다. 캐시는 FishingSpot의 명시 PlaceNameMain/Sub 또는 TerritoryType.PlaceNameRegion/PlaceName으로 묶고 **FishingSpot.Order 오름차순**으로 정렬한다. 해금은 **FishingSpot RowId**의 비트이며 Order를 비트 인덱스로 쓰지 않는다. 상태 마스크0x04가 발견 표시와 연결됨을 정적 처리 경로에서 확인했다. 실제 사람 클릭의 관찰 결과로 확대하지 않는다.
- 실행 계약: addon 주소/가시성/준비·노드 형태/컴포넌트 종류 → 유효 벡터 범위/클릭 항목·렌더러 결합 → Agent.Mode0/AddonId/지역 → 제목 지도·전체 행 순번·해당 지역의 연속 순번/행 수 → 시트 Order → 현재 캐릭터의 로드/ContentId/PlayerState 해금 비트와 수첩 상태 일치. 모두 통과한 미발견만 기존 카탈로그의 좌표로 요청한다. 발견은 `Discovered`, 범위 밖 해금/읽기 실패는 `DiscoveryUnknown`, 교차 불일치는 `DiscoveryMismatch`로 남긴다. try/catch로 네이티브 접근 실패를 복구한다고 가정하지 않는다.
- 시트 검사는 양쪽333행/77그룹·화면 구조/행 식별/Order/좌표 지문 일치를 확인했다. 중복 Order가 있는 특수 그룹1개(해역 ID10026~10030)는 매핑 불가로 남긴다. **ClientStructs의 선언된 해금 BitCount329 또는 버퍼 상한 밖인 ID330~337 등에는 지도를 요청하지 않는다.** 내장 일반 낚시터 좌표가 없는 해역도 제외한다. 이는 발견한 항목으로 바꾸는 판정이 아니다.
- 캐릭터 ID는 클릭 시점에 관리 값으로 복사하고 지도 요청 실행 직전에 다시 대조한다. 로그아웃/다른 캐릭터에는 오래된 요청을 실행하지 않는다. 이벤트/Framework 구독은 Dispose에서 제거하고 지도 큐도 플러그인 종료 때 비운다. UI 언어를 상태나 식별에 쓰지 않는다.
- 진단 `fish-guide-native/v5`에 `FishingNoteMap/v1` 한 줄을 추가했다. `LastState/Check/Clicks/IndexLoaded/Areas/SpotId/AreaId/Ordinal/Flags/ItemCount`는 마지막 클릭의 관리 값이며 현재 캐릭터의 실시간 표본을 뜻하지 않는다. 주소/캐릭터 식별자는 출력하지 않는다. `Requested`는 지도 큐 접수이며 실제 핀 표시 성공을 뜻하지 않는다.
- 검사: KR 별도·글로벌 별도·KR 정규·최소 지원15.0.3.6 별도 Debug 빌드 모두 경고0/오류0, 한영1,115키와 형식 인자 일치. KR/글로벌 사용 멤버 메타데이터/IL 대조 Breaking0/Uncovered0이며 기존 UI 루트 크기 차이3건은 Review다. 패치 후 로그 계약 점검은5언어 각각29/29, 기준선145행 변경0이다. 테스트는 추가/실행하지 않았다. 근거는 로컬 `.cache/undiscovered-spot-review/`의 시트/메타데이터/정적 판독이며 원시 실행 파일·어셈블리·역어셈블은 Git에 넣지 않는다.
- 기존 ClientStructs 의존성의 고정 소스를 확인했으며 외부 코드 복제나 새 자료/라이선스 도입은 없다. [KR AgentFishingNote](https://github.com/aers/FFXIVClientStructs/blob/7b9966e7b400998a7ef03ac67cc0e3771a9be8e1/FFXIVClientStructs/FFXIV/Client/UI/Agent/AgentFishingNote.cs)·[글로벌 AgentFishingNote](https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/Agent/AgentFishingNote.cs), [KR TreeList/행](https://github.com/aers/FFXIVClientStructs/blob/7b9966e7b400998a7ef03ac67cc0e3771a9be8e1/FFXIVClientStructs/FFXIV/Component/GUI/AtkComponentTreeList.cs)·[글로벌 TreeList/행](https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Component/GUI/AtkComponentTreeList.cs). 사용하는 컴포넌트/이벤트/벡터 멤버도 설치 DLL 양쪽으로 대조했다.
- **실기 대기:** 정규 Debug DLL을 로드하고 게임 낚시 수첩에서 미발견 일반 낚시터2개를 각각 왼쪽 클릭한다. 기대: 각 지역 지도와 해당 낚시터 핀, 다른 미발견 항목을 누르면 그 위치로 교체. 발견한 항목·지역 제목·우클릭·단순 선택 이동/수첩 다시 열기에는 플러그인의 추가 지도 요청이 없어야 한다. 목록 스크롤/지역 변경 뒤에도 클릭한 행과 핀을 대조하고 재로드·재로그인 때 과거 요청이 재생되지 않는지 확인한다. 무반응이면 수첩 진단 보고서의 `FishingNoteMap/v1` 한 줄부터 요청한다. KR·글로벌 모두 실제 클릭/좌표 대조는 아직 하지 않았다. 빌드 성공을 실기 완료로 보지 않으며 원격 게시도 하지 않았다.

### 첫 KR 클릭 차단과 컴포넌트 검사 보완 (2026-11-15)

- 사용자 제공 `FishingNoteMap/v1` 한 줄은 `LastState=UnsupportedShape; Check=TreeComponent; Clicks=9; IndexLoaded=True; Areas=77`이었다. 클릭/색인은 작동했으며 컴포넌트 검사에서 중단된 것이 확인됐다. v1은 널·노드 수·컴포넌트 종류를 한 코드로 묶었으므로 이 한 줄만으로 실제 노드 수나 정확한 하위 실패를 확정하지 않는다. 지도 표시 성공으로 기록하지 않는다.
- 정적 원본의7노드를 실행 중 노드 수7~16 제한의 근거로 쓰던 검사를 제거했다. 실행 중 목록은 렌더러를 복제할 수 있으며 원본 노드 수와 실행 중 할당 용량은 서로 다르다. `NodeListCount > 0 && NodeListCount <= NodeListSize`, Component BaseType·TreeList 종류·소유 노드 역참조를 대조한다. 이후 행/렌더러·시트 순번·해금 교차 검사는 유지한다. 새 게임 호출/쓰기·임의 오프셋·시그니처는 추가하지 않았다.
- 보고서를 `fish-guide-native/v6`·`FishingNoteMap/v2`로 올렸다. 기존 마지막 클릭 필드 뒤에 `ComponentNodes/ComponentCapacity/ComponentKind`를 추가하고 `TreeComponentMissing/TreeNodeCapacity/TreeComponentInfo/TreeComponentKind/TreeComponentOwner`로 실패를 나눈다. 이는 v1의 어느 하위 조건에서 막혔는지 재확인하기 위한 관리 값이며 주소/캐릭터 식별자는 없다.
- KR/글로벌 고정 revision의 [KR AtkUldManager](https://github.com/aers/FFXIVClientStructs/blob/7b9966e7b400998a7ef03ac67cc0e3771a9be8e1/FFXIVClientStructs/FFXIV/Component/GUI/AtkUldManager.cs)·[글로벌 AtkUldManager](https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Component/GUI/AtkUldManager.cs)에서 노드 수/할당 크기·BaseType과 Objects의 캐스팅 계약을 확인했다. 관련 설치 DLL 멤버도 양쪽으로 대조한다. 외부 소스 복제/도입은 없다.
- KR 별도→글로벌 별도→KR 정규 Debug 빌드 경고0/오류0, 한영1,115키/인자 일치. 최종 사용 멤버329개 대조 Breaking0/Uncovered0, 기존 UI 루트 크기 Review3이며 근거는 `.cache/undiscovered-spot-review/native-fix-comparison.json`이다. 테스트는 추가/실행하지 않았다. **수정본 확인 절차:** 같은 정규 경로의 DLL을 다시 로드하고 미발견 항목을 왼쪽 클릭한다. 기대는 해당 지도와 핀이다. 계속 무반응이면 `FishingNoteMap/v2` 한 줄만 확인하며, 발견한 항목의 추가 동작 없음도 유지돼야 한다.
- **KR 대표 정상 확인:** `2b7eade` 수정본 안내 뒤 사용자가 “잘 되는 중”이라고 보고했다(2026-11-15). 이번 대화의 미발견 항목 클릭→지도/핀 동작에 대한 대표 정상 보고로 기록한다. 지역/항목 ID·정확한 좌표 대조·발견한 항목의 무반응·스크롤/지역 변경·재접속/재로드·해금 상한 밖 항목·글로벌 실기는 개별 확인되지 않았다. 구형 `TreeComponent`의 정확한 하위 원인이나 모든 낚시터의 정상 동작까지 확정하지 않는다. 이번 기록 갱신에서는 DLL 재빌드·테스트·원격 게시를 하지 않았다.

## 낚시 이동 취소 방지 개발본 (2026-11-17)

- 사용자 요청: 실수로 이동 키 또는 마우스 양쪽 버튼을 눌러 낚싯대를 접는 일을 막고 ‘중단’ 기술로 종료하는 옵션이다. 타이머 설정→캐스팅 알림 상단에 기본 꺼짐으로 추가했다. `Timer.PreventMovementCancel` 선택 필드로 공통 저장/백업하며 기존 schema26/백업 형식1을 유지한다. 누락은 false이고 알림 프리셋 적용은 바꾸지 않는다. 공개0.10.4.0 산출물/설치 JSON에는 포함하지 않았다.
- 공개 `IKeyState`는 키 상태를 변경할 수 있지만 채팅·재지정 키·마우스 전체를 건드릴 필요가 없어 사용하지 않았다. `NativeFishingMovementGuard`가 실행 중 ClientStructs의 `FishingEventHandler.StaticVirtualTablePointer->CancelByPlayerMovement` 주소를 얻고 정확한 생성 delegate로 `IGameInteropProvider.HookFromAddress`를 만든다. 임의 오프셋·자체 시그니처·게임 메모리 필드 쓰기·입력/기술/게임 명령 실행은 추가하지 않는다. 이 기능은 기존 읽기 전용 관찰과 별개로 사용자가 켠 이동 취소 처리 차단이다.
- KR wasdcxz15.0.3.9 / 글로벌 goatcorp15.0.4.0의 설치 DLL에서 위 주소 접근자·delegate `(FishingEventHandler*, bool, bool) -> void`·생성된 가상 함수 호출 IL과 `FishingState`를 대조했다. 두 bool의 개별 의미를 추측해 분기하지 않고 원본 통과 시 그대로 전달한다. 차단의 의미는 해당 이동 취소 함수에 한정하며 모든 낚시 종료 원인 차단으로 확대하지 않는다.
- 고정 소스: [KR EventHandler](https://github.com/aers/FFXIVClientStructs/blob/7b9966e7b400998a7ef03ac67cc0e3771a9be8e1/FFXIVClientStructs/FFXIV/Client/Game/Event/EventHandler.cs)·[KR FishingEventHandler](https://github.com/aers/FFXIVClientStructs/blob/7b9966e7b400998a7ef03ac67cc0e3771a9be8e1/FFXIVClientStructs/FFXIV/Client/Game/Event/FishingEventHandler.cs), [글로벌 EventHandler](https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Event/EventHandler.cs)·[글로벌 FishingEventHandler](https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Event/FishingEventHandler.cs). ClientStructs는 MIT이며 기존 참조의 공개 API만 사용하고 소스 파일을 복제/가공하지 않았다. 같은 목적의 [HaselTweaks 사례](https://github.com/Haselnussbomber/HaselTweaks/blob/7fe2a16e0efafda78cf7ca2294eacf945ca2866b/HaselTweaks/Tweaks/PreventMovementReelIn.cs)는 AGPL-3.0으로 조사 참고만 했으며 코드/파일 도입은 없다.
- 실행 계약: 매 호출에서 Framework 스레드, 현재 로그인/로드/캐릭터·어부/지역 전환 없음, 공개 Fishing43, 현재 EventFramework handler와 콜백 self의 동일성, 정적/실제 vtable 동일성 및 후크 주소 일치, 기존 reader의 캐릭터·단계0~12/선택 생미끼 범위를 검사한다. 시전/입질/낚아채기/결과·소장품/루어/다음 시전 대기 PoleReady만 차단하고 None/Quitting/Unk11은 통과한다. 단계만으로 어종·성공을 추론하지 않는다. 객체 포인터를 보관하거나 Draw에서 읽지 않는다.
- 실패·수명: 계약 실패는 원본 처리로 돌아가며 이 기능만 사용 불가 코드로 표시한다. 후크 생성 실패는 옵션을 껐다 켜기 전 반복 생성하지 않는다. 옵션 해제는 다음 Framework 갱신에 후크를 정리하며 저장 반영 이후 콜백도 원본 통과한다. 캐릭터/직업/지역이 바뀌면 현재 계약부터 다시 확인하고 이전 보호 상태로 차단하지 않는다. 언로드는 disposed를 먼저 설정하고 후크/Framework 구독을 정리한다. 타이머 열림과 독립이며 서버 강제 중단/게임 자체 종료 방지는 보장하지 않는다.
- 검사: KR 별도→글로벌 별도→KR 정규 Debug 빌드 경고0/오류0. 한영1,197키/인자 일치. 사용 멤버345개 KR↔글로벌 메타데이터 비교 Breaking0/Uncovered0, 기존 UI 루트 크기 Review3이다. 근거는 `.cache/movement-guard-review/native-comparison.json`이며 `compare-native-runtime.ps1`에 새 Dalamud 후크 API 비교 범위를 추가했다. 테스트는 추가/실행하지 않았고 게임 실행/실기/원격 게시도 하지 않았다.
- 정규 개발 DLL: `DUCKBILL_ROOT/src/DuckbillFisher.Plugin/bin/Debug/DuckbillFisher.dll`. 실제 루트와 별도 KR/글로벌 DLL은 HANDOFF를 따른다. 공개판 고정 DLL과 같은 후보로 취급하지 않는다.

### 실기 확인 순서와 기대 결과

1. 위 정규 DLL을 로드하고 `/dbfs ct`→타이머 설정→캐스팅 알림에서 옵션을 켠다. 기본 꺼짐도 확인한다.
2. 직접 투척한 뒤 이동 키(사용자 지정 키 포함)와 마우스 양쪽 버튼을 각각 누른다. 기대는 낚싯대 유지이며 자동 이동/재투척은 없어야 한다. 입질 대기뿐 아니라 한 번 낚아챈 뒤 다음 투척 전에도 반복한다.
3. 채팅에 w 등을 입력하고 카메라를 돌린 뒤 직접 낚아채기·루어·‘중단’ 기술을 사용한다. 기대는 각 입력 유지와 ‘중단’에 따른 정상 종료다. 중단 후에는 평상시 이동이 가능해야 한다.
4. 옵션을 끄고 다시 직접 낚시한 뒤 이동한다. 기대는 종전처럼 이동으로 종료다. 옵션 켜짐/꺼짐 저장·재로드, 타이머 닫힘, 설정 백업 복원과 알림 프리셋 적용의 독립성도 확인한다.
5. 지역/직업 전환·재접속과 먼바다·소장품 선택 중의 동작, KR·글로벌 각각은 별도 확인한다. 실패하면 타이머 설정의 코드와 해당 단계/입력 방식만 우선 확인한다. 대표 정상 보고와 항목별 확인 범위는 아래를 따른다.

### KR 사용자 대표 정상 확인 (2026-11-17)

- `8756357` 개발본의 정규 DLL과 이동 키·마우스 양쪽 버튼/‘중단’ 확인 절차를 안내한 뒤 사용자가 “잘됨”이라고 보고했다. 현재 KR 환경의 이동 취소 방지 기능에 대한 대표 정상 확인으로 기록한다. 어떤 키/버튼·낚시 단계와 ‘중단’ 기술을 각각 확인했는지는 별도 명시되지 않았으므로 모든 항목의 개별 완료로 확대하지 않는다.
- 옵션 해제·기본값/저장·백업·프리셋 독립성·타이머 닫힘·재로드/세션 전환·먼바다/소장품·글로벌은 개별 확인 대기다. 이번 갱신은 사용자 확인 기록만 반영하며 DLL 재빌드·테스트·푸시/배포는 하지 않았다.

### 간헐적 무동작과 옵션 위치 보완 개발본 (2026-11-17)

- 공개0.10.5.0 이후 사용자가 옵션을 켜도 간헐적으로 동작하지 않으며 반복해서 껐다 켜자 회복했다고 보고했다. 당시 실패 코드·입력/낚시 단계는 없어 실제 원인을 확정하지 않는다. 앞선 대표 정상 보고를 철회하거나 모든 조합이 정상이라고 확대하지 않는다.
- 정적 조사에서 두 복구 방해 경로를 확인했다. KR15.0.3.9·글로벌15.0.4.0 설치 DLL 양쪽의 `Hook<T>.FromAddress`는 `HookManager.FollowJmp`를 거쳐 백엔드를 만들고, `Hook.Address`는 그 백엔드 대상 주소를 반환한다. 기존 코드는 이를 ClientStructs vtable의 원래 진입 주소와 직접 비교해 정상적인 주소 정리도 `ContractMismatch`로 통과시킬 수 있었다. 이제 후크 생성에 전달한 ClientStructs 진입 주소를 보관해 같은 진입 주소끼리 비교한다. 현재 handler/self·vtable·스레드/캐릭터·플래그·기존 reader의 단계/생미끼 범위 검사는 유지하며 자체 점프 해석·새 시그니처·객체 포인터 보관을 추가하지 않았다. 설치 DLL의 관련 생성자/주소 접근자·후크 생성 IL 근거는 `.cache/movement-guard-fix-review/hook-address-contract.json`이다.
- 후크 생성/활성화 실패를 옵션 해제까지 고정하던 처리는 단조 시계 기준5초 간격 재시도로 바꿨다. 현재 캐릭터/어부·지역 전환 검사를 통과할 때만 재시도하며 연속 실패의 경고는 최초1회만 남긴다. 옵션 해제와 언로드는 기존처럼 후크를 정리하고, 준비/실행 계약 실패에는 원본을 통과시킨다.
- 사용자 선택에 따라 옵션과 실패 코드를 메인 설정→‘낚시 편의’로 옮겼다. 저장 키/기본값/schema/백업 호환은 유지한다. 메인 옵션은 필드별 요청으로 기존 타이머 편집 큐와 합치며 타이머 알림/효과음 편집과 닫기 저장은 최신 이동 방지 값을 보존한다. 타이머의 시계 아이콘은 타이머 설정 열기/닫기 토글로 바꿨고, 어종 상세의 프리셋 관리는 기존처럼 설정을 연다.
- 검사: 최종 코드 KR 별도→글로벌 별도→KR 정규 Debug 경고0/오류0, 한영1,200키/인자 일치. KR↔글로벌 사용 멤버342개 대조 Breaking0/Uncovered0, 기존 UI 루트 크기 Review3이다. 근거는 `.cache/movement-guard-fix-review/native-comparison.json`이다. 테스트는 요청이 없어 추가/실행하지 않았으며 게임 실기·원격 게시도 하지 않았다. 공개0.10.5.0 고정 DLL/ZIP은 바꾸지 않았다.
- **수정본 KR 대표 정상 보고:** `eafb351` 정규 개발 DLL과 수정 내용·확인 절차를 안내한 뒤 사용자가 “잘 되는듯 함”이라고 보고했다(2026-11-17). 이번 수정본의 대표 정상 보고로 기록하며 시계 토글·옵션 위치·이동 방지·‘중단’을 각각 확인했다고 확대하지 않는다. 실제 실패 경로의 원인 확정이나 장시간 재발 없음도 뜻하지 않는다. 이번 기록 갱신은 문서만 수정하며 DLL 재빌드·테스트·푸시/배포는 하지 않았다.
- **개별 확인 순서와 잔여:** HANDOFF의 정규 개발 DLL을 다시 로드한 뒤 (1) 타이머 시계 두 번 클릭으로 설정 열기→닫기, (2) 메인 설정→낚시 편의에서 옵션을 한 번 켜고 직접 투척→이동 키/마우스 양쪽 버튼→낚아챈 뒤 다음 투척 전까지 낚싯대 유지, (3) ‘중단’으로 정상 종료와 옵션 해제 후 종전 이동 취소, (4) 타이머 설정을 함께 열어 알림/효과음을 편집·닫아도 이동 옵션 유지, (5) 재로드 후 저장값·한영 표시를 확인한다. 위 대표 보고로 각 항목을 개별 완료 처리하지 않는다. 재발하면 메인 설정의 실패 코드와 발생 단계/입력 방식만 먼저 확인한다. 후크 생성 실패 자체의5초 복구와 글로벌/전환·먼바다·소장품 조합은 별도 대기다.

### 켜 둔 상태로 시작하면 무동작하는 문제 보완 개발본 (2026-11-25)

- 사용자 보고: 옵션을 켜 둔 상태에서는 동작하지 않고, 한 번 껐다 켜야 동작한다. 실패 코드는 보고되지 않았다.
- 코드 검토: 설정값·판정(캐릭터/어부·플래그·핸들러·단계)은 호출마다 새로 계산하며 끄고 켜기로 바뀌는 상태는 후크를 새로 만드는 일뿐이다. 이 PC의 KR Dalamud 로그(2026-11-25)에서 0.10.5.1의 후크는 로그인 뒤 어부로 직업을 바꾼 순간(15:12:00) 만들어졌다. 다른 설치 플러그인 DLL에 같은 함수 이름 참조는 없었다. 그 시점에 만든 후크가 왜 동작하지 않는지는 확정하지 못했다(가설).
- 변경: 후크 생성을 어부 확인 시점에서 실제 낚시 상태 플래그가 켜진 첫 프레임으로 미뤘다. 수동 복구(나중에 다시 생성)와 같은 시점을 자동으로 맞추는 것이다. 생성은 한 번만 하며 매 낚시마다 다시 만들지 않는다. 기존 실행 계약 검사·5초 재시도·옵션 해제/언로드 정리는 그대로이며 생성 때 Dalamud 로그에 1줄을 남긴다.
- 검사: KR 별도→정규 Debug 경고0/오류0, 한영1,204키/인자 일치. 테스트는 요청이 없어 실행하지 않았고 글로벌 참조 빌드·게임 실기·배포는 하지 않았다.
- **배포:** 사용자 지시로 실기 전에 0.10.5.2로 배포했다. [배포 기록](../releases/RELEASE-0.10.5.2.md).
- **확인 대기:** 0.10.5.2로 업데이트(또는 설치본을 끄고 정규 개발 DLL을 로드)한 뒤, 옵션을 켜 둔 채 게임 재시작(또는 재로드)→로그인→어부→첫 투척 중 이동 시 낚싯대가 유지되는지 본다. 껐다 켜지 않아야 한다. 실패하면 메인 설정의 실패 코드와 dalamud.log의 `FishingMovementGuard` 줄을 확인한다.
