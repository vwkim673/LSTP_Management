# LTSP_Management — 프로젝트 개요

## 프로젝트 목적

항만 크레인(LTSP) 관리 시스템. Windows Forms(.NET 4.8) 기반 GUI 애플리케이션으로, PLC 및 다수의 비전 센서 모듈(ZedX 카메라, T-Mini 카메라, CPS 모듈)과 TCP/IP 소켓 통신을 수행하며 컨테이너 착지/정렬 상태를 실시간으로 감시·제어한다.

---

## 파일 구조

```
LTSP_Management/
├── Program.cs              # 진입점
├── Form1.cs                # 메인 UI, 타이머 루프, PLC 수신 파싱
├── Form1.Designer.cs       # UI 레이아웃 (자동생성)
├── Send_Receive.cs         # 각 소켓 클라이언트 ConnectionCheck·OnReceive·DataSend 정의 (Form1 partial)
├── AsyncSocekt_ILK_2.cs    # 비동기 소켓 라이브러리 (AsyncSocket, AsyncSocket_Old)
├── GlobalVar.cs            # 전역 변수(SocketVar 구조체, LaneStatus, ChildProcessSupervisor 등)
├── Common.cs               # IniUtil, QueueWrapper, AsyncLoggerWrapper, PerformChecker 유틸
├── RetrieveClass.cs        # FTP 파일 다운로드 비동기 관리 (RetrieveManager)
├── IOItem.cs               # IO 아이템 모델 (PLC 데이터 매핑)
├── DataListViewer.cs       # IO 리스트 뷰어
├── ListViewColumnSorter.cs # ListView 정렬 헬퍼
├── SvoUtil.cs              # SVO2 파일 유틸
├── formSetup.cs            # 설정 다이얼로그
└── Properties/             # 리소스, 설정
```

---

## 소켓 연결 관리

### 소켓 클래스 (`AsyncSocekt_ILK_2.cs`)

두 클래스가 공존한다:

- **`AsyncSocket_Old`** — 레거시 버전. 타임아웃을 `DateTime`으로 측정.
- **`AsyncSocket`** — 현재 사용 버전. `Stopwatch` 기반 타임아웃, `Buffer.BlockCopy` 사용, Sender 참조를 이벤트 파라미터로 전달.

공통 패턴:
```
BeginConnect → ConnectCallback → BeginRead(ReadCallback) 반복
BeginWrite(WriteCallback)
```
수신 데이터는 `RcvLengthSize`로 고정 길이를 설정하면 분할 패킷을 자동으로 누적(`RcvdLength`)한 뒤, 완성 시에만 `OnReceive` 이벤트를 발생시킨다.  
수신 길이 초과 시 마지막 완성 셋만 사용하고 나머지 바이트는 `RcvdBufferData`에 보관한다.

### 연결된 소켓 목록

| 변수명 | 대상 | 포트 | 방향 | 버퍼 길이 |
|--------|------|------|------|-----------|
| `Socket_PLC` | PLC (Siemens 계열) | INI 설정 | TCP Client | Recv: 60 / Send: 42 |
| `FLZ_Client` | Front-Left ZedX | 8888 | TCP Client | 200 / 200 |
| `FRZ_Client` | Front-Right ZedX | 8888 | TCP Client | 200 / 200 |
| `CLZ_Client` | Center-Left ZedX | 9999 | TCP Client | 200 / 200 |
| `CRZ_Client` | Center-Right ZedX | 9999 | TCP Client | 200 / 200 |
| `RLT_Client` | Rear-Left T-Mini (localhost) | INI | TCP Client | 50 / 50 |
| `RRT_Client` | Rear-Right T-Mini (localhost) | INI | TCP Client | 50 / 50 |
| `CPS_Client` | CPS T-Mini (localhost:8001) | 8001 | TCP Client | 50 / 50 |
| `ZB1/2/3_CPS_Client` | ZedBox CPS 1/2/3 | 8888 | TCP Client | 200 / 200 |
| `CLODS_Client` | CLODS (localhost:8002) | 8002 | TCP Client | 50 / 50 |

### ConnectionCheck 흐름 (`Send_Receive.cs`)

각 소켓마다 `XxxConnectionCheck()` 메서드가 있으며 패턴은 동일하다:

```
1. 소켓 객체 미생성 시 → AsyncSocket 생성 + 이벤트 핸들러 등록 + RcvLengthSize 설정
2. !Connected && !Connecting 시:
   - 지수 백오프: delaySec = Min(10, 3 + ReconnectFailCount * 2)
   - SafeResetXxx() 후 Connect(IPEndPoint) 호출
3. Connected 시:
   - ReconnectFailCount = 0
   - 최초 연결 직후 초기화 명령 1회 전송 (bInitSend 플래그)
```

재연결 대기 시간은 실패 횟수에 따라 3초~10초로 점진적으로 늘어난다.

---

## 타이머 구조 (Thread 생성 포함)

### `Event_Timer` (250ms, `System.Timers.Timer`)

`Form1_Load`에서 생성. **ThreadPool 스레드**에서 실행된다.

```
Event_Timer_Tick():
  1. Reconnection_Delay 3초마다:
     - 각 XxxConnectionCheck() 호출 (소켓 재연결 관리)
     - ConnectionCheck() (PLC)
  2. PLCData_Send 간격(INI 설정, 기본 500ms)마다:
     - DataSetup() → Send_data() (PLC로 데이터 전송)
  3. 200ms마다: LaneStatusUpdate()
  4. 500ms마다: HeartBeat_Check_CPS()
```

### `Display_Timer` (500ms, `System.Timers.Timer`)

UI 표시 갱신용. `Invoke`를 통해 UI 스레드에서 실행.

### Retrieve 스레드 (온디맨드)

파싱 중 `bRetrieve_Data_Ready` 상태변화(Rising Edge) 감지 시, 중복 방지 플래그(`GlobalVar.XxxRetrieve_thread_on`)를 확인하고 새 스레드 생성:

```csharp
// 구형 방식 (코드에 남아 있으나 주석처리)
Thread retrieveDataThread = new Thread(GetFileSCP);
retrieveDataThread.Start("FRONT_LEFT");

// 현재 사용 방식 (RetrieveClass.cs)
RetrieveManager.TryStartRetrieve(location);  // Task.Run 기반
```

`RetrieveManager`는 `ConcurrentDictionary<string, SemaphoreSlim>`으로 location별 동시 실행을 1개로 제한한다.

### `ChildProcessSupervisor` (`GlobalVar.cs`)

T-Mini / CPS 프로세스를 감시하며 비정상 종료 시 자동 재시작한다.  
`System.Threading.Timer`로 5초마다 헬스체크 → `EnsureRunning()` 호출.  
종료 이벤트(`Process.Exited`) 발생 시 `ThreadPool.QueueUserWorkItem`으로 재시작 처리.

---

## 데이터 수신 처리

### PLC 수신 (`SendPLC_OnReceive`, `Form1.cs:138`)

```csharp
lock(OnReceiveLockObj)  // Monitor.Enter/Exit
{
    Array.Copy(Data, 0, DataValue1, 0, Receive_Length);
    DataParse();   // IOItem 해시테이블에서 PLC 비트 파싱 → GlobalVar 갱신
}
```

`DataParse()`는 `IOList` 해시테이블(`IOItem` 객체)에서 IO 이름으로 값을 읽어 `GlobalVar`의 각 상태 변수에 대입한다.  
Rising Edge / Falling Edge 감지(`IOItems.IsRisingEdge`, `IsFallingEdge`)로 로깅 시작·종료, 프로세스 활성화 등을 처리한다.

### 비전 모듈 수신 (`XxxOnReceive`, `Send_Receive.cs`)

각 소켓별로 독립적인 락 오브젝트를 사용:

```csharp
lock(FLZ_OnReceiveLockObj)  // Monitor.Enter/Exit
{
    ParseCommand(currentData, ref GlobalVar.FLZ_sVar);  // SocketVar 구조체 갱신
    FLZ_DataSend(MakeCommand(currentData, ref GlobalVar.FLZ_sVar));  // 에코 송신
}
```

**`ParseCommand()`** — 수신 200바이트에서 비트 파싱:
- `[0..1]` : 하트비트 (ushort). 이전 값과 비교해 fault 카운트.
- `[2]` : 상태 비트 (Connected, ModelLoaded, SensorConnected 등)
- `[4..7]` : 감지 좌표 (cone_x, cone_y, prob 등, 2바이트씩)
- `[18..47]` : mm 단위 편차 출력 (Int32, 4바이트씩)
- `[48]` : 결과 비트 (Landout, CLPS, CLPS_OK, hole, cone 등)

**`MakeCommand()`** — 전송 200바이트 구성:
- `[0..1]` : 수신 하트비트 그대로 복사 (echo)
- `[2..5]` : PLC에서 받은 크레인 상태 비트 (TZ cycle, SPRD 상태 등)
- `[6..9]` : 목표/현재 호이스트 위치 (short)
- `[10..17]` : 트롤리 위치 (Int32)
- `[18]` : 센서 명령 비트 (Stream, Process, Logging, Retrieve, OccupancyCheck)
- `[20..23]` : LaneNum, BlockNum (short)

### CLODS 소켓 수신 (`ZB1/2/3_CPS_OnReceive`)

ZedBox CPS 소켓은 좌우 카메라 각각의 점유 상태와 CLPS 결과를 `SocketVar.bCLODS_*` 필드로 파싱.

---

## 전역 상태 관리

### `GlobalVar` (정적 클래스)

모든 소켓 변수는 `GlobalVar`에 집중 관리된다. 스레드 안전성은 각 `OnReceive` 핸들러의 `Monitor.Enter/Exit`에만 의존하며, `GlobalVar` 필드 자체에는 별도 락이 없다.

### `SocketVar` (구조체)

각 센서 소켓의 송신 설정과 수신 상태를 하나의 구조체에 담는다.  
`Reset()` 메서드로 모든 필드를 false/0으로 초기화.

### `LaneStatus` (구조체)

레인 1~6의 점유·CPS·작업 상태를 관리. `GlobalVar.lane_status[6]` 배열.

---

## 설정 파일

| 파일 | 역할 |
|------|------|
| `INI/Config.ini` | PLC IP·포트·버퍼 길이, 각 센서 Enable/경로, 픽셀-mm 변환 계수 |
| `INI/IP_List.ini` | Jetson 보드 IP 목록 (JETSON1~7) |
| `ConfigDB/Stereo_Module.mdb` | IO 리스트 DB (Access MDB) |
| `ConfigDB/SCIMSIO_Message_Definition.mdb` | IO 메시지 정의 DB |

---

## 주요 의존성

| 라이브러리 | 용도 |
|-----------|------|
| Emgu.CV 4.8 | OpenCV 래퍼 (카메라 이미지 처리) |
| DebugWindowTextLogger | UI 텍스트박스 로깅 (비동기 래퍼: `AsyncLoggerWrapper`) |
| MessageObject.dll | 소켓 메시지 객체 |
| Microsoft.Office.Interop.Access.Dao | MDB 파일 접근 |
| Microsoft.WindowsAPICodePack | 파일 다이얼로그 |

---

## 알려진 이슈 / 설계 주의사항

- `Send_Receive.cs`의 `GetFileSCP` + `Thread` 방식 코드가 주석으로 남아 있다. 실제 사용은 `RetrieveManager.TryStartRetrieve()` (Task 기반).
- `GlobalVar`의 대부분 필드가 `static`이고 락이 없으므로, `OnReceive` 핸들러 외부에서 쓰기 시 레이스 컨디션에 주의.
- `AsyncSocket.Reset()`은 기존 소켓을 닫고 새 `Socket` 객체를 생성한다. 이전 버전은 `Thread.Abort()`를 사용했으나 현재는 소켓 리셋으로 교체됨 (v1.0.0.12 커밋).
- `FLZ_OnDisconnect`에서 `FRZ_sVar`를 리셋하는 복사·붙여넣기 버그가 있다 (`GlobalVar.FRZ_sVar = default` 대신 `GlobalVar.FLZ_sVar = default`여야 함).
- `Event_Timer`는 `System.Timers.Timer`이므로 Elapsed 핸들러가 ThreadPool에서 실행된다. UI 접근은 반드시 `Invoke` 필요.

### FTP 부하 시 Thread 수 급증 (2026-04-29 분석, 미수정)

- **[HIGH] `CopyToAsync` 타임아웃 없음** (`RetrieveClass.cs:197`): `FtpWebRequest.Timeout`/`ReadWriteTimeout`은 초기 연결 단계만 커버한다. 데이터 전송 중 FTP 서버가 응답을 멈추면 `CopyToAsync`가 수 분간 블록되어 ThreadPool 스레드를 점유한다.
- **[HIGH] 최대 7개 location 동시 FTP 다운로드** (`RetrieveClass.cs`): 각 location이 독립적인 `SemaphoreSlim`을 사용하므로 전체 location이 동시 실행 가능하다. ZedX 계열은 `.svo2` + `.tar.gz` 2파일 순차 다운로드로 부하가 더 크다. ThreadPool 포화 → .NET 자동 스레드 주입으로 Thread 수 증가.
- **[MEDIUM] `Task.Run` fire-and-forget** (`RetrieveClass.cs:27`): Rising edge마다 무조건 ThreadPool Task를 생성한다. 세마포어가 중복 실행을 막더라도 Task 생성 자체는 발생한다.
- **[LOW] `ConnectCallback`에서 Timer 무조건 생성** (`AsyncSocekt_ILK_2.cs:1134`): `EndConnect` 성공 여부와 무관하게 Timer가 생성된다. `Reset()`이 `_timer = null`을 하지 않아 stale 콜백 도착 시 orphan Timer가 생길 수 있다.

> 상세 분석은 `DEVLOG.md` 2026-04-29 항목 참조.
