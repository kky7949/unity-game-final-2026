# 손님이 식탁을 먹어요 · 에셋과 레퍼런스

이 문서는 Unity 프로젝트를 GitHub에 올릴 때 에셋 출처와 사용 범위를 확인하기 위한 기록이다. 아래 경로는 `HungryGuests` 폴더를 기준으로 한다.

## 화면과 연출 레퍼런스

| 작품 | 참고한 점 | 이 프로젝트에 적용한 방식 |
| --- | --- | --- |
| Firewatch | 전경과 원경을 겹쳐 공간의 깊이를 만들고, 넓은 여백으로 메뉴를 읽게 하는 구도 | 골목 건물, 식당, 인도의 깊이를 나누고 왼쪽 어두운 여백에 제목과 메뉴를 배치했다. [Campo Santo](https://www.firewatchgame.com/) · [The Art of Firewatch](https://media.gdcvault.com/gdcchina15/slides/Ng_Jane_Art%20of%20Firewatch_EN.pdf) |
| DREDGE | 차가운 주변색 속에서 작은 따뜻한 광원이 시선의 목적지가 되는 방식 | 청회색 저녁 골목에 호박색 창문과 가로등을 배치했다. [Black Salt Games 공식 프레스킷](https://www.dredge.game/press-kit) |
| Unpacking | 작은 생활 소품으로 공간의 성격을 전하는 방식 | 가게 앞 입간판, 화분, 발매트와 첫 손님으로 식당임을 보여준다. [Witch Beam 공식 게임 사이트](https://www.unpackinggame.com/) · [개발자 발표 소개](https://www.gamedeveloper.com/marketing/unpacking-a-narrative-through-1-000-household-items) |

참고 작품의 이미지, 화면 캡처, 로고, 캐릭터, 폰트, 모델, 음원은 프로젝트에 포함하지 않았다. 타이틀의 식당과 소품은 Unity 기본 메시와 프로젝트 재질로 만든 독자적인 세트다.

## 이번 작업에서 추가한 외부 에셋

| 에셋 및 출처 | 파일과 적용 범위 | 라이선스 |
| --- | --- | --- |
| [ambientCG · Wood Floor 051](https://ambientcg.com/view?id=WoodFloor051) | `Assets/03.Art/Restaurant/Surfaces/WoodFloor051_1K-JPG_Color.jpg`, `WoodFloor051_1K-JPG_NormalGL.jpg`. 1K JPG 원본의 컬러·노멀 맵을 512px로 줄여 홀 바닥과 목재 마감에 사용. | [CC0 1.0](https://docs.ambientcg.com/license/) |
| [ambientCG · Paving Stones 082](https://ambientcg.com/view?id=PavingStones082) | `Assets/03.Art/Restaurant/Surfaces/PavingStones082_1K-JPG_Color.jpg`, `PavingStones082_1K-JPG_NormalGL.jpg`. 512px로 줄여 골목과 주방 바닥에 사용. | [CC0 1.0](https://docs.ambientcg.com/license/) |
| [ambientCG · Plaster 001](https://ambientcg.com/view?id=Plaster001) | `Assets/03.Art/Restaurant/Surfaces/Plaster001_1K-JPG_Color.jpg`, `Plaster001_1K-JPG_NormalGL.jpg`. 512px로 줄이고 색을 조정해 식당 외벽과 홀 벽에 사용. | [CC0 1.0](https://docs.ambientcg.com/license/) |
| [Jua Regular](https://github.com/google/fonts/tree/main/ofl/jua) | `Assets/03.Art/Restaurant/Jua-Regular.ttf`. 타이틀 제목, 식당 간판과 조리대 이름표에 원본 TTF를 적용. | [SIL Open Font License 1.1 원문](Assets/05.Licenses/Jua-OFL.txt) |
| [Gowun Batang Bold](https://github.com/google/fonts/tree/main/ofl/gowunbatang) | `Assets/03.Art/Restaurant/GowunBatang-Bold.ttf`. 이전 타이틀 글꼴로 보관. | [SIL Open Font License 1.1 원문](Assets/05.Licenses/GowunBatang-OFL.txt) |

저장소에 필요한 자료는 장면이 참조하는 이미지, 폰트, 재질 및 각 `.meta` 파일이다. 원본 압축에는 Unity에서 쓰지 않는 Blender, USD, MaterialX 등의 파일도 들어 있어, 위에 기록한 이미지 맵만 가져왔다.

## 기존 에셋과 프로젝트 제작 파일

| 용도 | 에셋과 출처 |
| --- | --- |
| 가구와 음식 | [Kenney Furniture Kit](https://opengameart.org/content/furniture-kit), [Kenney Food Kit](https://opengameart.org/content/food-kit), CC0. |
| 손님 모델과 애니메이션 | [Quaternius LowPoly Animated Monsters](https://opengameart.org/content/lowpoly-animated-monsters), CC0. |
| 버튼, 식사, 파손과 조리 | [Kenney Interface Sounds](https://opengameart.org/content/interface-sounds), [StarNinjas 씹는 소리](https://opengameart.org/content/7-eating-crunches), [rubberduck 나무 효과음](https://opengameart.org/content/100-cc0-metal-and-wood-sfx), [AntumDeluge 불소리](https://opengameart.org/content/fire-crackling), [TinyWorlds 끓는 물](https://opengameart.org/content/boiling-water-loops), [qubodup 빵 먹는 소리](https://freesound.org/people/qubodup/sounds/816237/)·[씹는 소리](https://freesound.org/people/qubodup/sounds/816236/), [SeanPorio 마시는 소리](https://freesound.org/people/SeanPorio/sounds/519268/), CC0. |
| 카드와 접시 | [Brian MacIntosh 카드 효과음](https://opengameart.org/content/playing-card-sounds), [bbrocer 도자기 접시](https://freesound.org/people/bbrocer/sounds/382643/), CC0. 접시 집기·버리기 효과음에 같은 녹음을 잘라 사용. |
| 레스토랑 재즈와 보관 중인 이전 배경음 | `Assets/04.Audio/dining_jazz.mp3`, `Assets/04.Audio/street_jazz.mp3`. [Alex McCulloch의 Public Domain Jazz](https://opengameart.org/content/public-domain-jazz), [Electronic Jazz Chromatic](https://opengameart.org/content/electronic-jazz-chromatic), CC0. |
| 보관 중인 이전 문 효과음 | [Oiboo Door Open SFX](https://opengameart.org/content/door-open-sfx), CC0. |
| 현재 바깥 음악, 문종, 샐러드 손질 효과음 | `Assets/04.Audio/street_evening_bossa.wav`, `door_bell.wav`, `salad_chopping.wav`. 프로젝트에서 합성한 음원. |
| 단계별 조리 효과음 | `Assets/04.Audio/dough_*.wav`, `stock_pour.wav`, `soup_season.wav`, `tomato_rinse.wav`, `salad_plate.wav`, `skewer_*.wav`. 반죽, 붓기, 씻기, 담기와 굽는 소리를 프로젝트에서 합성했다. 빵을 굽고 수프를 끓이는 단계는 기존 녹음을 쓴다. |
| 현재 타이틀, 간판과 오프닝 숏 | `Assets/01.Scene/Title.unity`, `Assets/01.Scene/HungryGuests.unity`, `Assets/02.Scripts/Editor/HungryGuestsArtDirection*.cs`, `Assets/02.Scripts/HungryGuestsOpeningIntro.cs`, `Assets/02.Scripts/HungryGuestsTitleMotion.cs`, `Assets/03.Art/Restaurant/Twilight Scrim.png`. Unity 장면, 조명, 기본 메시, 카메라와 Canvas로 제작. |
| 일차별 안내 사진과 원형 게이지 | `Assets/03.Art/Restaurant/Guides/Day*.jpg`는 실제 일곱 영업 씬을 편집기 카메라로 찍어 저장한 이미지. `Guest Ring.png`는 UI용으로 이 프로젝트에서 생성한 테두리. |
| 확장 주방과 홀, 조리대, 버섯 꼬치, 새 손님 의상 | `Assets/02.Scripts/Editor/HungryGuestsRestaurantExpansion.cs`, `HungryGuestsRecipeStations.cs`에서 Unity 기본 메시와 프로젝트 재질로 제작했다. 새 손님은 기존 손님의 이동·착석 리그를 재사용한다. 7일차 외관은 타이틀의 창, 차양과 간판 제작 코드를 공유한다. |
| 쓰레기봉투와 깨진 접시 조각 | `Assets/02.Scripts/HungryGuestsGame.Waste.cs`에서 Unity 기본 메시로 만들고 게임 안에서 배치한다. 기존 종이 쓰레기 모델과 같은 수거 동작을 사용한다. |

기존 모델의 라이선스 사본과 사운드 출처는 [Assets/05.Licenses](Assets/05.Licenses)에 함께 보관한다.
Windows 배포 폴더에는 `Tools → HungryGuests → Build Windows` 명령이 생성하는 `Licenses` 폴더를 포함한다.

## 변경과 검토 범위

- 타이틀 UI는 `Title.unity → Title UI → Title → Panel`, 3D 배경은 `Twilight Restaurant`에서 수정한다.
- 오프닝 길이와 구도는 `HungryGuestsOpeningIntro.cs`에서 고친다. 타이틀을 통해 시작할 때 한 번 요청하며, 끝나면 기존 출근 위치와 카메라로 돌아간다.
- 새 외부 자료는 이미지 컬러·노멀 맵과 TTF다. 실행 코드나 외부 Unity 패키지를 가져오지 않았다. 게임 실행 중 추가 다운로드와 외부 서비스 호출이 필요하지 않다.
