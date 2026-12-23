# Bastion

저주받은 성채에 들어간 기사가 타락한 수호자를 쓰러뜨리는 2D 액션 플랫포머입니다.
Unity 6 2D 과정에서 장마다 조금씩 만들어 완성하는 게임의 전체 프로젝트입니다.

## 받는 방법

Unity `6000.6.7f1`로 엽니다. 처음 열 때는 그림과 소리를 가져오느라 몇 분 걸립니다.

```bash
git clone https://github.com/kjinwoo1234/SBSGameAcademy_Sample_MyBastion.git
```

`Assets/_Bastion/Scenes/Title`을 열고 플레이합니다.

## 장마다 달린 태그

`chNN` 태그는 그 장을 끝낸 상태입니다. 막힌 장의 태그와 내 프로젝트를 견주거나, 앞 장의 태그에서 이어서 시작할 수 있습니다.

```bash
git switch --detach ch20
```

| 태그 | 끝낸 내용 |
|---|---|
| `ch01`~`ch05` | 프로젝트, 씬, 첫 스크립트, 그림 가져오기 |
| `ch06`~`ch10` | 입력, 물리 이동, 점프, 수치 에셋 |
| `ch11`~`ch14` | 타일맵, 배경, 충돌, 카메라 |
| `ch15`~`ch20` | 애니메이션, 상태 머신, 콤보, 체력, 타격감 |
| `ch21`~`ch24` | 해골, 마법사, 화염구, 공격 예고 |
| `ch25`~`ch27` | 보스, 함정, 체크포인트, 물약 |
| `ch28`~`ch33` | 체력바, 게임 흐름, 대화, 타이틀, 소리, 일시정지 |
| `ch34`~`ch36` | 테스트, 빌드, 터치 조작 |

## 조작

| 행동 | 키보드 | 게임패드 |
|---|---|---|
| 이동 | ← → | 왼쪽 스틱 |
| 점프, 공중 점프 | ↑ | A |
| 공격 | Z | X |
| 구르기 | X | RB |
| 대화 | ↓ | Y |
| 일시정지 | Esc | Start |

## 테스트

**Window > General > Test Runner**의 PlayMode 탭에서 Run All을 누르면 테스트 44개가 돕니다.

## 크레딧

그림
- 기사, 보스, 정령, 촛대, 물약: 이 과정을 위해 새로 제작
- 해골: Monsters Creatures Fantasy, LuizMelo (CC0)
- 성채 배경, 타일, 마법사, 수호령: GothicVania Church Pack, ansimuz (CC0)
- 함정: Animated Traps, Stealthix (CC0)

글꼴
- Galmuri, 이민서 (SIL Open Font License 1.1)
- Liberation Sans, TextMesh Pro 기본 글꼴 (SIL Open Font License 1.1)

소리
- 효과음과 배경음: 이 과정을 위해 새로 제작
