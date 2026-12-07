# 손님이 식탁을 먹어요

[에셋 라이선스와 화면 레퍼런스](ART_REFERENCES.md)

타이틀에서 **영업 시작**을 누르면 약 3초 동안 저녁 식당의 전경과 출입문을 비춘 뒤 1일차 출근길로 이어진다. **Enter** 또는 **Esc**로 연출을 건너뛸 수 있다. 타이틀 메뉴는 마우스와 **↑ / ↓ / Enter**로 조작한다.

Unity 5.6.7f1에서 제작한 식당 운영 게임이다. 1일차부터 마지막 7일차까지 플레이할 수 있다. [타이틀 씬](Assets/01.Scene/Title.unity)을 열고 Play를 누른 뒤 **영업 시작**을 누르면 [식당 씬](Assets/01.Scene/HungryGuests.unity)의 왼쪽 인도에서 출발한다. 오른쪽으로 걸으면 카메라가 가게 정면을 보여준다. 문 밖의 `CLOSED` 표지판을 상호작용 키로 바꾸면 손님들이 골목에서 걸어온다.

타이틀의 **조작법**에서 현재 키를 확인할 수 있다. **설정**에서 배경음·효과음과 이동·상호작용·재시작 키를 바꿀 수 있다. 매일 출근길에 문 앞까지 가면 그날의 **개점 전** 안내가 한 번 열린다. **영업·마감** 탭에서 주문, 접시, 쓰레기 처리를 확인할 수 있다. F1로 안내를 다시 열면 현재 단계에 맞는 탭과 설정한 상호작용 키가 표시된다. 아래는 기본 키다.

윈도우 실행 파일은 처음 켜면 모니터 크기에 맞는 창으로 시작한다. 타이틀이나 영업 중 **설정 → 화면**에서 창 모드, 전체 화면, 해상도를 고를 수 있다. **적용** 후 12초 안에 **유지**를 누르면 다음 실행에도 적용된다.

| 기본 키 | 동작 |
| --- | --- |
| Enter | 영업 시작 또는 다시 하기 |
| WASD / 방향키 | 이동 |
| E | 가까운 카운터나 식탁에서 음식 집기·놓기 |
| Tab 길게 | 개점 전 가까운 가구의 배치 모드 |
| F2 | 배치 모드에서 가구를 시계 방향으로 90도 회전 |
| F1 | 오늘의 조작과 규칙 사진 안내 |
| R | 처음부터 다시 시작 |
| Esc | 오프닝 건너뛰기, 영업 중 설정 열기, 타이틀에서 종료 |

## 출근 장면 편집하기

- **Storefront**에는 간판, 창문, 지붕, 문이 있다. 편집 모드에서 위치를 보려면 Storefront를 잠시 활성화한다. 플레이 중에는 카메라 스크립트가 플레이어 위치에 따라 외관 표시를 전환한다.
- **Outdoor Service Area → Work Arrival Start**는 플레이어가 출발하는 곳이고, **Work Arrival Camera**는 처음 가게를 비추는 카메라의 위치와 각도다.
- **Arrival Street → Street Tracking Camera**에서 인도를 따라가는 첫 화면을 조절한다. **Reveal Start**와 **Reveal End** 사이를 걸으면 카메라가 **Work Arrival Camera**의 가게 정면 구도로 부드럽게 이동한다.
- [HungryGuestsGame.cs](Assets/02.Scripts/HungryGuestsGame.cs)의 `ArrivingForWork`는 첫 입장이나 개점까지 출근 카메라를 유지한다. `RestaurantRound.Prepare()`가 개점 전 대기 상태를 만들고, 문 밖 표지판을 사용하면 `TryOpen()`이 손님 입장을 시작한다.
- **Outdoor Service Area → Courtyard Exit Camera**는 가게에서 나갔을 때 보이는 구도다. 카메라의 **Outdoor Renderers**에 연결된 실외 바닥, 거리 소품, 쓰레기통은 실외에서 표시된다. 문과 쓰레기통의 조작 범위는 카메라와 별도로 관리된다.

영업을 시작하면 손님이 왼쪽 인도에서 차례로 걸어온다. 첫 손님이 앉는 순간 영업 타이머가 시작된다. 각 손님의 주문과 대기 시간은 자기 자리에 앉을 때 시작한다. 왼쪽 슬라임 식탁에는 빵, 오른쪽 해골 식탁에는 수프를 놓는다. 잘못 놓은 음식은 E로 집어 옮길 수 있다.

손님은 2.2초간 식사하고 잠시 앉아 있다가 일어나 문 밖으로 나간다. 두 주문이 끝나면 타이머가 멈추고 마감 준비가 시작된다. 손님이 떠난 식탁에서 빈 그릇을 집어 밖의 쓰레기통에서 비우고, 문 옆 표지판을 `CLOSED`로 돌린다. 두 식탁이 깨끗하고 표지판이 닫혔으면 실내 카운터에서 마감할 수 있다.

빈 식탁에는 그릇이 놓여 있지 않다. 빵은 접시째, 수프는 그릇째 운반한다. 손님이 먹고 나면 빈 그릇이 남고, 그릇을 집어 비우면 식탁에 아무것도 남지 않는다.

손님이 오래 기다리면 공격 예고가 뜬다. 예고 중 해당 식탁에 올바른 음식을 놓으면 공격이 멈춘다. 처음 물린 식탁은 영업 시간이 5초 줄고, 두 모서리가 사라진 뒤에는 식탁 전체를 잃을 수 있다. 모든 식탁을 잃거나 시간이 끝나면 목숨 하나가 차감된다.

Unity의 **Tools → HungryGuests** 메뉴에서 에셋 임포트 검사, 플레이 흐름 검사, Windows 빌드를 실행할 수 있다. Windows 빌드는 프로젝트 상위 폴더의 `Builds/HungryGuests`에 생성된다.

## Canvas 편집하기

`Title.unity`의 **Title UI**에서 타이틀을 편집하고, `HungryGuests.unity`의 **Restaurant UI**에서 **HUD**와 **Results**를 편집한다. 결과 화면의 배치를 보려면 편집 모드에서 Results를 잠시 활성화할 수 있다.

- 글씨는 해당 오브젝트의 **Text**에서, 위치와 크기는 **Rect Transform**에서 조정한다.
- **영업 시작**은 `HungryGuestsTitle.StartService()`에서 페이드와 식당 씬 로드를 요청한다. `HungryGuestsOpeningIntro`가 오프닝을 재생한 뒤 `HungryGuestsCamera`에 시점을 넘긴다. `HungryGuestsGame`은 개점 전, 영업·정리, 결과의 프레임 처리를 각 메서드에서 담당한다.
- 결과 화면의 **다시 하기**는 현재 식당을 초기화하며, **타이틀로**는 `HungryGuestsCanvas.ReturnToTitle()`에서 타이틀 씬을 로드한다.
- `Refresh()`는 첫 손님이 앉으면 영업 시간을 표시한다. `RefreshContextHud()`는 조작 키와 플레이어 대사를 화면 하단에 배치한다. `PositionOver()`는 조작 대상의 3D 좌표를 화면 위치로 바꿔 작은 흰빛을 붙인다. [HungryGuestsCanvas.cs](Assets/02.Scripts/HungryGuestsCanvas.cs) · [HungryGuestsCanvas.Context.cs](Assets/02.Scripts/HungryGuestsCanvas.Context.cs)
- [HungryGuestsGame.cs](Assets/02.Scripts/HungryGuestsGame.cs)의 `TryInteractionHint()`는 현재 위치와 음식·그릇 상태를 확인해 가능한 행동을 하나 표시한다. 영업을 연 뒤 20초가 지나면 평상시 안내와 흰빛이 사라진다. 개점 준비, 누르는 중인 조리 게이지, 마감 안내는 필요한 시점에 다시 표시된다. **설정 → 상호작용 안내**에서 안내를 끌 수 있다.
- [HungryGuestsSettings.cs](Assets/02.Scripts/HungryGuestsSettings.cs)의 `TryBind()`는 중복 키를 검사하고 `PlayerPrefs`에 저장한다. [HungryGuestsSoundscape.cs](Assets/02.Scripts/HungryGuestsSoundscape.cs)가 배경음과 효과음 설정을 각 오디오 소스에 적용한다. 타이틀의 **Controls Overlay**, **Settings Overlay**에서 각 Canvas의 배치를 편집한다.

## 모션과 효과 편집하기

- [HungryGuestsPlayerLook.cs](Assets/02.Scripts/HungryGuestsPlayerLook.cs)의 `LateUpdate()`는 플레이어가 프레임 사이에 실제로 이동한 거리를 계산한다. 거리에 따라 팔·다리의 각도를 반대로 움직이고 몸을 조금 들어 올린다. 씬의 **Waiter Rig**에는 정면을 구분할 수 있는 눈, 챙, 앞치마와 팔·다리 관절이 들어 있다.
- [RestaurantGuest.cs](Assets/02.Scripts/RestaurantGuest.cs)의 `ShowMealMotion()`은 식사 중 몸을 식탁 쪽으로 가볍게 숙인다. [HungryGuestsEffects.cs](Assets/02.Scripts/HungryGuestsEffects.cs)의 `Meal()`과 `Wood()`는 음식과 식탁을 먹기 시작하는 순간 각각 다른 파티클을 만든다. **Meal and Table Crumbs**의 Particle System에서 중력과 재질을, 스크립트에서 개수와 크기를 조정한다.
- [HungryGuestsCamera.cs](Assets/02.Scripts/HungryGuestsCamera.cs)의 `LateUpdate()`에서는 문이 열리기 시작할 때 **Doorway Threshold → Audio Source**를 한 번 재생한다.

## 1일차 코드 읽기

씬의 **Guest Entrance**에는 출발점(`Outside`)과 내비메시에 진입하는 지점(`Inside`)이 있다. **Guest Seats**에는 손님이 걸어갈 의자 앞 위치(`Chair Approach`)가 있다. `Slime Seat`와 `Skeleton Seat`는 각각 의자 아래에 있어 의자를 움직이면 좌판 기준점도 움직인다.

- [RestaurantGuest.cs](Assets/02.Scripts/RestaurantGuest.cs)의 `MoveToSeat()`는 입구 통과, 내비메시 이동, 착석을 순서대로 처리한다. `SitDown()`은 의자를 당기고 손님이 자리잡을 때 다시 밀어 넣는다. Inspector에서 손님의 **Chair Pull Distance**를 바꾸면 의자가 빠지는 거리를 조절할 수 있다.
- [HungryGuestsGame.cs](Assets/02.Scripts/HungryGuestsGame.cs)의 `UpdateGuests()`는 손님의 착석이 끝나면 주문 문구를 표시한다. 같은 착석 상태를 확인해 해당 식탁의 서빙을 허용한다.

1. [RestaurantRound.cs](Assets/02.Scripts/RestaurantRound.cs)의 `Advance()`는 실제로 흐른 시간을 처리한다. 아직 식사를 마치지 않은 손님의 대기 시간이 여기서 늘어난다. 공격의 5초 페널티는 `SpendTime()`으로 영업 시간에만 적용한다.
2. 1일차의 고정 주문은 `TableFor()`로 식탁을 찾는다. 이후에는 `AssignTable()`이 손님과 식탁을 연결하고, 착석하면 주문을 정한다.
3. [HungryGuestsGame.cs](Assets/02.Scripts/HungryGuestsGame.cs)의 `UpdateTableAttack()`은 제한 시간이 지난 공격을 이번 프레임의 서빙 입력보다 먼저 처리한다. 제한 시간 안에 놓은 음식은 먹는 동작이 끝나기 전에도 식탁을 보호한다.

## 퇴장과 마감 코드 읽기

- [RestaurantGuest.cs](Assets/02.Scripts/RestaurantGuest.cs)의 `LeaveRestaurant()`은 의자에서 일어나 기존 입구까지 걸어간 뒤 화면에서 손님을 숨긴다.
- [RestaurantRound.cs](Assets/02.Scripts/RestaurantRound.cs)의 `TryCollectDish()`, `TryEmptyDish()`, `TryClose()`는 그릇을 한 개씩 운반하고 두 식탁을 정리한 뒤에 마감하는 규칙을 관리한다.
- 씬의 **Closing Stations**에서 쓰레기통 모델과 상호작용 지점 `Empty Dish Here`, 카운터 상호작용 지점 `Close at Counter`를 조정할 수 있다.
- **Outdoor Service Area**의 `Doorway Threshold`는 카메라가 바뀌는 기준이고, `Outdoor Camera Center`는 바깥에서 화면 중앙에 보일 위치다. [HungryGuestsCamera.cs](Assets/02.Scripts/HungryGuestsCamera.cs)가 두 시점 사이를 연결한다.

## 일차별 영업

1·3·5일차 마감 뒤 카드 세 장을 확인하고 한 장을 고른다. 4·6일차에는 서로 다른 카드 두 장을 표시한 후 **선택 확정**을 누른다. 확정 전에는 체크된 카드를 다시 눌러 바꿀 수 있다. 4~6일차에는 강화 가능한 보유 능력이 후보에 들어가며, 강화할 능력이 둘 이상이면 30% 확률로 두 번째 강화 후보가 나온다. 같은 능력을 고르면 카드집에 사본이 겹쳐 표시되고 실제 능력 수치도 오른다.

빠른 걸음을 아직 얻지 못했다면 4·5·6일차 마감에서도 각각 35% 확률로 처음 등장한다. 이미 보유한 경우에는 강화 후보 규칙을 따른다.

### 코드 읽는 순서

1. 타이틀에서 게임을 시작한 뒤 `HungryGuestsGame.Update()`가 개점 준비, 영업, 마감을 나눈다. 이동과 상호작용을 연결하는 곳이다. [HungryGuestsGame.cs](Assets/02.Scripts/HungryGuestsGame.cs)
2. `RestaurantRound`는 주문, 제한 시간, 파손을 기록한다. `RestaurantGuest`는 그 결과를 바탕으로 걷기, 착석, 퇴장 동작을 실행한다. [RestaurantRound.cs](Assets/02.Scripts/RestaurantRound.cs) · [RestaurantGuest.cs](Assets/02.Scripts/RestaurantGuest.cs)
3. `HungryGuestsJourney.Complete()`가 마감 때 카드 후보를 만들고, `Select()`와 `SelectPair()`가 선택을 확정한다. Canvas는 이 기록으로 카드집과 일차 표시를 갱신한다. [HungryGuestsJourney.cs](Assets/02.Scripts/HungryGuestsJourney.cs) · [HungryGuestsCanvas.Cinematics.cs](Assets/02.Scripts/HungryGuestsCanvas.Cinematics.cs)
4. `HungryGuestsGame.Cooking.cs`와 `HungryGuestsGame.Furniture.cs`처럼 점으로 이어진 파일은 모두 `partial`로 나눈 같은 클래스다. IDE에서 함수 이름으로 찾으면 해당 기능을 수정할 파일로 바로 갈 수 있다. [조리](Assets/02.Scripts/HungryGuestsGame.Cooking.cs) · [가구 배치](Assets/02.Scripts/HungryGuestsGame.Furniture.cs)
5. `Assets/02.Scripts/Editor`에는 저장된 씬을 만드는 명령, 에셋 가져오기 검사, 자동 플레이, Windows 빌드 메뉴가 있다. Unity는 이 폴더를 편집기 전용으로 컴파일하므로 Windows 실행 파일에는 도구 코드가 포함되지 않는다. [Editor 도구](Assets/02.Scripts/Editor)

| 신규 증강 | 레벨당 효과 |
| --- | --- |
| 가뿐한 발밑 | 바닥 쓰레기로 인한 이동 감속 8%p 감소 |
| 가벼운 작별 | 다 먹은 손님이 일어나기까지의 대기 20% 감소 |
| 두 번째 기회 | 코스 손님이 접시를 먹었을 때 회복하는 인내심 10%p 증가 |
| 긴 팔 | 실내 상호작용 거리 20cm 증가. 최대 2레벨 |
| 여벌 앞치마 | 최대 목숨 1개 증가, 획득 시 목숨 1개 충전. 최대 2레벨 |

| 일차 | 손님 | 식탁 | 새로 배우는 조리와 동선 |
| --- | ---: | ---: | --- |
| 1 | 2 | 2 | 준비된 빵과 수프 서빙 |
| 2 | 4 | 2 | 오븐과 냄비로 단품 조리 |
| 3 | 6 | 2 | 반죽과 육수 준비, 선반 1개, 2코스 |
| 4 | 8 | 3 | 토마토 손질과 샐러드, 주문 변경 |
| 5 | 10 | 3 | 요리별로 정리한 주방, 버섯 꼬치, 선반 2개 |
| 6 | 12 | 4 | 홀 확장, 각 메뉴에 중간 조리 단계 추가 |
| 7 | 14 | 5 | 타이틀 식당으로 출근, 라운지, 네 메뉴 전체 운영과 선반 3개 |

2일차부터 개점 전에 조리할 수 있다. 작업대에서 상호작용 키를 길게 누르고, 3일차부터는 준비와 마무리 작업대를 차례로 사용한다. 완성한 음식은 키를 놓고 다시 눌러 집는다. 식사를 마친 손님의 빈 접시를 들면 바로 다음 손님이 앉고, 2코스의 첫 접시를 들면 다음 음식을 놓을 수 있다. 첫 접시를 오래 두면 손님이 접시를 깨먹어 인내심을 30% 회복하고, 조각은 바닥에 남긴다.

개점 전 빈손으로 가구에 가까이 가서 **Tab**을 길게 누른다. 누른 채 이동 키로 위치를 고르고, **F2**로 90도 회전한 뒤 상호작용 키로 확정한다. 확정 전 Tab을 놓으면 취소된다. 식기세척기와 주방 쓰레기통도 같은 조작으로 옮길 수 있다. 다음 일차에도 배치 위치와 방향이 이어지며, 확장 공사로 자리나 통로가 막힌 경우에는 그 가구의 기본 배치를 사용한다. 조작 안내와 플레이어 대사는 화면 하단에 표시된다.

접시는 식기세척기에 넣는다. 바닥 쓰레기와 접시 조각은 따로 남고, 근처에서는 플레이어의 이동이 느려진다. 바닥에 세 개가 쌓이거나 하나가 18초 이상 남으면 손님 인내심 감소 속도가 25% 빨라진다. 주방 통에 바닥 쓰레기를 세 개 모으면 봉투가 나온다. 봉투를 들어 문 밖 쓰레기통에 버린다.

4일차부터는 아직 음식이 나오지 않은 주문을 손님이 바꾸기도 한다. 손님 옆 안쪽 원은 인내심이고 바깥쪽 붉은 원은 분노다. 줄 손님에게 자기 식탁을 물리거나 틀린 음식을 받으면 분노가 반씩 찬다. 두 번 차면 예고 후 옆 식탁을 한입 물고 돌아온다. 예고 동안 맞는 음식을 놓으면 공격이 취소된다. 줄 손님은 순서와 관계없이 자기 인내심이 바닥나면 식탁으로 달려든다. 한입 물고 돌아오면 인내심이 절반 차고, 다시 바닥나면 또 달려들 수 있다.

개점 2.5초 후 왼쪽 인도에서 첫 손님이 출발한다. 뒤이어 오른쪽 골목에서 두 번째 손님이 들어온다. 식사를 마친 손님은 같은 문을 지나 오른쪽 골목 끝으로 걸어간다.

- [RestaurantKitchen.cs](Assets/02.Scripts/RestaurantKitchen.cs)의 `Hold()`가 조리 시작, 키를 놓은 경우, 조리 완료를 처리한다.
- [RestaurantRound.cs](Assets/02.Scripts/RestaurantRound.cs)의 `ChooseOrder()`와 `TryServe()`가 식탁별 주문과 남은 음식을 관리한다.
- [RestaurantWaste.cs](Assets/02.Scripts/RestaurantWaste.cs)가 바닥 조각의 수와 나이, 실내 통의 양과 봉투를 기록한다.
