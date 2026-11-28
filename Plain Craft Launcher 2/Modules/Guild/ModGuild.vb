Imports System.IO
Imports System.Net.Http
Imports System.Net.Sockets
Imports System.Security.Cryptography
Imports System.Text
Imports Newtonsoft.Json.Linq

''' <summary>
''' 玄剑公会账号接入（PCL2 定制版专用）。
''' 采用 OAuth 2.0 授权码 + PKCE（公共客户端 pcl2-launcher），
''' 回环地址接收授权码，令牌用 Windows DPAPI 加密后落盘，不写注册表明文。
''' </summary>
Public Module ModGuild

#Region "常量"

    ''' <summary>公会官网地址，所有接口都挂在这里。</summary>
    Public Const GuildSite As String = "https://xuanjian.top"
    ''' <summary>OAuth 客户端 ID（官网后台「玄剑启动器（PCL2 定制版）」，公共 PKCE）。</summary>
    Public Const GuildClientId As String = "pcl2-launcher"
    ''' <summary>回环回调端口，必须与官网后台登记的 redirect_uri 完全一致。</summary>
    Public Const GuildRedirectPort As Integer = 17666
    ''' <summary>回环回调路径，必须与官网后台登记的 redirect_uri 完全一致。</summary>
    Public Const GuildRedirectPath As String = "/oauth/callback"
    ''' <summary>申请的权限范围。</summary>
    Public Const GuildScopes As String = "read:user read:member cdn:read"
    ''' <summary>心跳间隔（毫秒）。</summary>
    Public Const GuildHeartbeatInterval As Integer = 300000
    ''' <summary>断网宽限期：超过这个时长没有成功联网校验，才要求重新登录（秒）。</summary>
    Public Const GuildOfflineGrace As Integer = 604800

    Private ReadOnly GuildRedirectUri As String = $"http://127.0.0.1:{GuildRedirectPort}{GuildRedirectPath}"

#End Region

#Region "状态"

    ''' <summary>当前 access_token，未登录时为空字符串。</summary>
    Public AccessToken As String = ""
    ''' <summary>当前 refresh_token。</summary>
    Public RefreshToken As String = ""
    ''' <summary>access_token 过期时间（Unix 毫秒）。</summary>
    Public AccessExpires As Long = 0
    ''' <summary>上次成功校验联网的时间（Unix 毫秒），用于断网宽限期。</summary>
    Public LastVerified As Long = 0
    ''' <summary>账号资料缓存（/api/launcher/profile 的 user 段）。</summary>
    Public Profile As JObject = Nothing
    ''' <summary>是否为已绑定游戏 ID 的公会成员。</summary>
    Public IsMember As Boolean = False
    ''' <summary>非成员原因：ok / frozen / no_game_id / not_member。</summary>
    Public MemberReason As String = "not_found"
    ''' <summary>红点与在线数据缓存（/api/launcher/sync 的结果）。</summary>
    Public SyncCache As JObject = Nothing
    ''' <summary>登录状态是否已从本地加载。</summary>
    Private IsLoadedFromDisk As Boolean = False
    Private HeartbeatTimer As System.Timers.Timer = Nothing
    Private ReadOnly TokenLock As New Object()

    ''' <summary>是否持有可用令牌（不校验联网）。</summary>
    Public ReadOnly Property IsLoggedIn As Boolean
        Get
            Return Not String.IsNullOrEmpty(AccessToken)
        End Get
    End Property

    ''' <summary>昵称，未登录时返回空字符串。</summary>
    Public ReadOnly Property DisplayName As String
        Get
            If Profile Is Nothing Then Return ""
            Return If(Profile.Value(Of String)("nickname"), Profile.Value(Of String)("username"))
        End Get
    End Property

#End Region

#Region "本地存储（DPAPI）"

    Private ReadOnly Property TokenFilePath As String
        Get
            Dim Dir = IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PCL")
            If Not Directory.Exists(Dir) Then Directory.CreateDirectory(Dir)
            Return IO.Path.Combine(Dir, "guild-auth.dat")
        End Get
    End Property

    ''' <summary>把令牌用 DPAPI（当前用户）加密后写入本地文件。</summary>
    Private Sub SaveToken()
        Try
            Dim Json As New JObject From {
                {"access_token", AccessToken},
                {"refresh_token", RefreshToken},
                {"expires_at", AccessExpires},
                {"last_verified", LastVerified}
            }
            Dim Plain = Encoding.UTF8.GetBytes(Json.ToString(Newtonsoft.Json.Formatting.None))
            Dim Cipher = ProtectedData.Protect(Plain, Nothing, DataProtectionScope.CurrentUser)
            File.WriteAllBytes(TokenFilePath, Cipher)
        Catch ex As Exception
            Logger.Warn(ex, "保存公会登录令牌失败")
        End Try
    End Sub

    ''' <summary>从本地文件读取并解密令牌。</summary>
    Private Sub LoadToken()
        Try
            If File.Exists(TokenFilePath) Then
                Dim Cipher = File.ReadAllBytes(TokenFilePath)
                Dim Plain = ProtectedData.Unprotect(Cipher, Nothing, DataProtectionScope.CurrentUser)
                Dim Json = JObject.Parse(Encoding.UTF8.GetString(Plain))
                AccessToken = If(Json.Value(Of String)("access_token"), "")
                RefreshToken = If(Json.Value(Of String)("refresh_token"), "")
                AccessExpires = If(Json.Value(Of Nullable(Of Long))("expires_at"), 0L)
                LastVerified = If(Json.Value(Of Nullable(Of Long))("last_verified"), 0L)
            End If
        Catch ex As Exception
            Logger.Warn(ex, "读取公会登录令牌失败，将要求重新登录")
            AccessToken = ""
            RefreshToken = ""
        End Try
    End Sub

    ''' <summary>清除本地令牌文件。</summary>
    Private Sub ClearTokenFile()
        Try
            If File.Exists(TokenFilePath) Then File.Delete(TokenFilePath)
        Catch ex As Exception
            Logger.Warn(ex, "删除公会登录令牌失败")
        End Try
    End Sub

#End Region

#Region "登录"

    ''' <summary>
    ''' 启动时调用（可在任意线程）：有可用令牌就静默续期并开始心跳，
    ''' 否则弹出遮挡层要求登录，未登录前无法使用启动器。
    ''' </summary>
    Public Sub Boot()
        LoadStateOnce()
        If Not IsLoggedIn Then
            ModGuildUi.ShowGate("请使用玄剑公会账号登录。")
            Return
        End If
        RunInNewThread(
            Sub()
                Try
                    If CheckTokenUsable() Then
                        LoadProfile()
                        ModGuildUi.RefreshDots()
                        ModGuildUi.HideGate()
                        HeartbeatStart()
                        Try
                            If FrmLaunchRight IsNot Nothing Then FrmLaunchRight.RefreshGuild()
                        Catch ex As Exception
                            Logger.Warn(ex, "刷新启动页玄剑公会卡片失败")
                        End Try
                    Else
                        ModGuildUi.ShowGate("登录状态已失效，请重新登录玄剑账号。")
                    End If
                Catch ex As Exception
                    Logger.Warn(ex, "校验玄剑账号登录状态失败")
                    ModGuildUi.ShowGate("无法连接玄剑官网，请检查网络后重试。")
                End Try
            End Sub, "GuildBoot", ThreadPriority.BelowNormal)
    End Sub

    ''' <summary>首次读取本地令牌。</summary>
    Public Sub LoadStateOnce()
        SyncLock TokenLock
            If IsLoadedFromDisk Then Return
            LoadToken()
            IsLoadedFromDisk = True
        End SyncLock
    End Sub

    ''' <summary>
    ''' 判断当前令牌是否还能用：本地未过期，或刷新成功，或仍在断网宽限期内。
    ''' </summary>
    Public Function CheckTokenUsable() As Boolean
        LoadStateOnce()
        If Not IsLoggedIn Then Return False
        Dim Now = GetTimeMs()
        '本地已过期，先尝试刷新
        If Now > AccessExpires - 60000 Then
            If Not TryRefresh() Then
                '刷新失败：若还在宽限期内（例如断网），继续保持登录态
                If LastVerified > 0 AndAlso Now - LastVerified < GuildOfflineGrace * 1000L Then Return True
                Logout()
                Return False
            End If
        End If
        '联网校验一次账号资料，失败时按宽限期处理
        Try
            If LoadProfile() Then
                LastVerified = GetTimeMs()
                SaveToken()
                Return True
            End If
        Catch ex As Exception
            Logger.Warn(ex, "校验公会账号资料失败")
        End Try
        If LastVerified > 0 AndAlso GetTimeMs() - LastVerified < GuildOfflineGrace * 1000L Then Return True
        Return False
    End Function

    ''' <summary>
    ''' 走一遍完整的浏览器授权流程（PKCE）。成功返回 True。
    ''' 必须在后台线程调用（会阻塞等待回环回调）。
    ''' </summary>
    Public Function StartLogin(Optional Feedback As Action(Of String) = Nothing) As Boolean
        Dim Verifier As String = RandomBase64Url(32)
        Dim Challenge As String = Base64UrlEncode(ComputeSha256(Encoding.ASCII.GetBytes(Verifier)))
        Dim State As String = RandomBase64Url(16)
        Dim Url As String =
            $"{GuildSite}/api/oauth/authorize?response_type=code&client_id={Uri.EscapeDataString(GuildClientId)}" &
            $"&redirect_uri={Uri.EscapeDataString(GuildRedirectUri)}" &
            $"&scope={Uri.EscapeDataString(GuildScopes)}" &
            $"&state={Uri.EscapeDataString(State)}" &
            $"&code_challenge={Uri.EscapeDataString(Challenge)}&code_challenge_method=S256"

        Dim Listener As TcpListener
        Try
            Listener = New TcpListener(IPAddress.Loopback, GuildRedirectPort)
            Listener.Start()
        Catch ex As Exception
            Logger.Error(ex, "公会登录回环端口被占用")
            Feedback?.Invoke($"端口 {GuildRedirectPort} 被占用，无法接收授权结果。请关闭占用该端口的程序后重试。")
            Return False
        End Try

        Try
            Feedback?.Invoke("已打开浏览器，请在网页中确认授权……")
            OpenWebsite(Url)
            Dim Deadline = GetTimeMs() + 300000
            Dim Code As String = Nothing
            Dim ReturnedState As String = Nothing
            Dim ErrorText As String = Nothing

            While GetTimeMs() < Deadline
                If Not Listener.Pending() Then
                    Thread.Sleep(120)
                    Continue While
                End If
                Using Client As TcpClient = Listener.AcceptTcpClient()
                    Using Stream As NetworkStream = Client.GetStream()
                        Dim Buffer(8191) As Byte
                        Dim Read As Integer = 0
                        Try
                            Stream.ReadTimeout = 4000
                            Read = Stream.Read(Buffer, 0, Buffer.Length)
                        Catch
                            Read = 0
                        End Try
                        Dim RequestLine As String = ""
                        If Read > 0 Then
                            Dim Text = Encoding.UTF8.GetString(Buffer, 0, Read)
                            Dim FirstLine = Text.Split(ControlChars.Lf)(0)
                            RequestLine = FirstLine.Trim()
                        End If
                        '解析 GET /oauth/callback?code=...&state=...
                        Dim Query As String = ""
                        Dim Parts = RequestLine.Split(" "c)
                        If Parts.Length >= 2 Then
                            Dim PathWithQuery = Parts(1)
                            Dim QIndex = PathWithQuery.IndexOf("?"c)
                            If QIndex >= 0 Then Query = PathWithQuery.Substring(QIndex + 1)
                        End If
                        If Query.Contains("code=") OrElse Query.Contains("error=") Then
                            For Each Pair In Query.Split("&"c)
                                Dim Kv = Pair.Split("="c)
                                If Kv.Length < 2 Then Continue For
                                Dim K = Uri.UnescapeDataString(Kv(0))
                                Dim Value = Uri.UnescapeDataString(Kv(1))
                                Select Case K
                                    Case "code"
                                        Code = Value
                                    Case "state"
                                        ReturnedState = Value
                                    Case "error", "error_description"
                                        ErrorText = Value
                                End Select
                            Next
                        End If
                        '回应浏览器
                        Dim Ok = Code IsNot Nothing
                        Dim Html As String =
                            "<!doctype html><meta charset=""utf-8""><title>玄剑公会</title>" &
                            "<body style=""font-family:system-ui,'Microsoft YaHei';background:#0d1626;color:#e8eefc;display:flex;align-items:center;justify-content:center;height:100vh;margin:0"">" &
                            "<div style=""text-align:center""><div style=""font-size:22px;font-weight:600;margin-bottom:12px"">" &
                            If(Ok, "登录成功", "登录未完成") & "</div><div style=""color:#93a4c4"">" &
                            If(Ok, "可以关闭此页面，返回启动器继续使用。", If(ErrorText, "授权未能完成，请回到启动器重试。")) &
                            "</div></div></body>"
                        Dim Body = Encoding.UTF8.GetBytes(Html)
                        Dim Header = Encoding.ASCII.GetBytes(
                            "HTTP/1.1 200 OK" & vbCrLf &
                            "Content-Type: text/html; charset=utf-8" & vbCrLf &
                            "Content-Length: " & Body.Length & vbCrLf &
                            "Connection: close" & vbCrLf & vbCrLf)
                        Try
                            Stream.Write(Header, 0, Header.Length)
                            Stream.Write(Body, 0, Body.Length)
                            Stream.Flush()
                        Catch
                            '浏览器提前关闭连接不影响结果
                        End Try
                    End Using
                End Using
                If Code IsNot Nothing OrElse ErrorText IsNot Nothing Then Exit While
            End While

            If ErrorText IsNot Nothing Then
                Feedback?.Invoke("授权失败：" & ErrorText)
                Return False
            End If
            If Code Is Nothing Then
                Feedback?.Invoke("等待授权超时，请重试。")
                Return False
            End If
            If ReturnedState <> State Then
                Feedback?.Invoke("授权校验失败（state 不匹配），请重试。")
                Return False
            End If

            Feedback?.Invoke("正在兑换访问令牌……")
            Return ExchangeCode(Code, Verifier, Feedback)
        Catch ex As Exception
            Logger.Error(ex, "公会登录失败")
            Feedback?.Invoke("登录失败：" & ex.Message)
            Return False
        Finally
            Try
                Listener.Stop()
            Catch
            End Try
        End Try
    End Function

    ''' <summary>用授权码换令牌。</summary>
    Private Function ExchangeCode(Code As String, Verifier As String, Optional Feedback As Action(Of String) = Nothing) As Boolean
        Dim Form As String =
            $"grant_type=authorization_code&code={Uri.EscapeDataString(Code)}" &
            $"&redirect_uri={Uri.EscapeDataString(GuildRedirectUri)}" &
            $"&client_id={Uri.EscapeDataString(GuildClientId)}" &
            $"&code_verifier={Uri.EscapeDataString(Verifier)}"
        Dim Content = Encoding.UTF8.GetBytes(Form)
        Dim Json As JObject
        Try
            Dim Raw = NetRequestByClient($"{GuildSite}/api/oauth/token", HttpMethod.Post, Content,
                "application/x-www-form-urlencoded", "application/json", 20000, Nothing, True)
            Json = JObject.Parse(Raw)
        Catch ex As Exception
            Logger.Warn(ex, "兑换访问令牌失败")
            Feedback?.Invoke("兑换令牌失败，请检查网络后重试。")
            Return False
        End Try
        If Json("access_token") Is Nothing Then
            Feedback?.Invoke("兑换令牌失败：" & If(Json.Value(Of String)("error_description"), Json.Value(Of String)("error")))
            Return False
        End If
        ApplyToken(Json)
        LastVerified = GetTimeMs()
        SaveToken()
        Return True
    End Function

    ''' <summary>用 refresh_token 续期。</summary>
    Public Function TryRefresh() As Boolean
        SyncLock TokenLock
            If String.IsNullOrEmpty(RefreshToken) Then Return False
            Try
                Dim Form As String =
                    $"grant_type=refresh_token&refresh_token={Uri.EscapeDataString(RefreshToken)}" &
                    $"&client_id={Uri.EscapeDataString(GuildClientId)}"
                Dim Content = Encoding.UTF8.GetBytes(Form)
                Dim Raw = NetRequestByClient($"{GuildSite}/api/oauth/token", HttpMethod.Post, Content,
                    "application/x-www-form-urlencoded", "application/json", 15000, Nothing, True)
                Dim Json = JObject.Parse(Raw)
                If Json("access_token") Is Nothing Then Return False
                ApplyToken(Json)
                LastVerified = GetTimeMs()
                SaveToken()
                Return True
            Catch ex As Exception
                Logger.Warn(ex, "刷新公会访问令牌失败")
                Return False
            End Try
        End SyncLock
    End Function

    Private Sub ApplyToken(Json As JObject)
        AccessToken = Json.Value(Of String)("access_token")
        If Json.Value(Of String)("refresh_token") IsNot Nothing Then RefreshToken = Json.Value(Of String)("refresh_token")
        AccessExpires = GetTimeMs() + If(Json.Value(Of Nullable(Of Long))("expires_in"), 0L) * 1000L
    End Sub

    ''' <summary>退出登录：吊销令牌并清除本地缓存。</summary>
    Public Sub Logout()
        Try
            If Not String.IsNullOrEmpty(RefreshToken) Then
                Dim Content = Encoding.UTF8.GetBytes("refresh_token=" & Uri.EscapeDataString(RefreshToken))
                NetRequestByClient($"{GuildSite}/api/oauth/revoke", HttpMethod.Post, Content,
                    "application/x-www-form-urlencoded", "application/json", 8000, Nothing, False, MakeLog:=False)
            End If
        Catch ex As Exception
            Logger.Warn(ex, "吊销公会令牌失败")
        End Try
        AccessToken = ""
        RefreshToken = ""
        AccessExpires = 0
        LastVerified = 0
        Profile = Nothing
        IsMember = False
        MemberReason = "not_found"
        SyncCache = Nothing
        ClearTokenFile()
        HeartbeatStop()
    End Sub

#End Region

#Region "接口调用"

    ''' <summary>带鉴权的 GET，遇到 401 自动刷新一次。</summary>
    Public Function ApiGet(Path As String, Optional RequireAuth As Boolean = True) As JObject
        If RequireAuth Then
            If Not IsLoggedIn Then Throw New Exception("尚未登录公会账号")
            If GetTimeMs() > AccessExpires - 60000 AndAlso Not TryRefresh() Then Throw New Exception("登录已过期，请重新登录")
        End If
        Dim Headers(,) As String = {{"Authorization", "Bearer " & AccessToken}}
        Dim Raw As String
        Try
            Raw = NetRequestByClient(GuildSite & Path, HttpMethod.Get, Nothing, Nothing, "application/json", 15000, Headers, True)
        Catch ex As Exception
            If RequireAuth AndAlso ex.Message.Contains("401") Then
                If TryRefresh() Then
                    Headers(0, 1) = "Bearer " & AccessToken
                    Raw = NetRequestByClient(GuildSite & Path, HttpMethod.Get, Nothing, Nothing, "application/json", 15000, Headers, True)
                Else
                    Throw
                End If
            Else
                Throw
            End If
        End Try
        Return JObject.Parse(Raw)
    End Function

    ''' <summary>带鉴权的 POST JSON。</summary>
    Public Function ApiPost(Path As String, Body As JObject) As JObject
        If Not IsLoggedIn Then Throw New Exception("尚未登录公会账号")
        If GetTimeMs() > AccessExpires - 60000 AndAlso Not TryRefresh() Then Throw New Exception("登录已过期，请重新登录")
        Dim Headers(,) As String = {{"Authorization", "Bearer " & AccessToken}}
        Dim Raw = NetRequestByClient(GuildSite & Path, HttpMethod.Post, Encoding.UTF8.GetBytes(Body.ToString(Newtonsoft.Json.Formatting.None)),
            "application/json", "application/json", 60000, Headers, True)
        Return JObject.Parse(Raw)
    End Function

    ''' <summary>拉取账号资料，成功后刷新 Profile / IsMember。返回是否成功。</summary>
    Public Function LoadProfile() As Boolean
        Try
            Dim Json = ApiGet("/api/launcher/profile")
            If Json.Value(Of Boolean?)("ok") <> True Then Return False
            Profile = TryCast(Json("user"), JObject)
            Dim MemberNode = TryCast(Json("member"), JObject)
            If MemberNode IsNot Nothing Then
                IsMember = MemberNode.Value(Of Boolean?)("is_member") = True
                MemberReason = If(MemberNode.Value(Of String)("reason"), "not_member")
            End If
            Return True
        Catch ex As Exception
            Logger.Warn(ex, "获取公会账号资料失败")
            Return False
        End Try
    End Function

    ''' <summary>拉取红点增量数据。</summary>
    Public Function LoadSync(Optional Since As String = Nothing) As JObject
        Try
            Dim Path = "/api/launcher/sync"
            If Not String.IsNullOrEmpty(Since) Then Path &= "?since=" & Uri.EscapeDataString(Since)
            Dim Json = ApiGet(Path)
            If Json.Value(Of Boolean?)("ok") = True Then SyncCache = Json
            Return Json
        Catch ex As Exception
            Logger.Warn(ex, "获取公会更新数据失败")
            Return Nothing
        End Try
    End Function

    ''' <summary>向玄剑姬提问，返回回答文本（失败时返回错误说明）。</summary>
    Public Function Ask(Question As String, Optional ConversationId As String = Nothing) As JObject
        Dim Body As New JObject From {{"question", Question}}
        If Not String.IsNullOrEmpty(ConversationId) Then Body("conversationId") = ConversationId
        Return ApiPost("/api/launcher/ask", Body)
    End Function

#End Region

#Region "心跳"

    ''' <summary>启动心跳（每 5 分钟一次），重复调用无副作用。</summary>
    Public Sub HeartbeatStart()
        If HeartbeatTimer IsNot Nothing Then Return
        HeartbeatTimer = New System.Timers.Timer(GuildHeartbeatInterval) With {.AutoReset = True}
        AddHandler HeartbeatTimer.Elapsed,
            Sub(sender As Object, e As System.Timers.ElapsedEventArgs)
                Try
                    Heartbeat()
                Catch ex As Exception
                    Logger.Warn(ex, "公会心跳失败")
                End Try
            End Sub
        HeartbeatTimer.Start()
        RunInNewThread(Sub()
                           Try
                               Heartbeat()
                           Catch ex As Exception
                               Logger.Warn(ex, "公会心跳失败")
                           End Try
                       End Sub, "GuildHeartbeat", ThreadPriority.BelowNormal)
    End Sub

    ''' <summary>停止心跳。</summary>
    Public Sub HeartbeatStop()
        If HeartbeatTimer Is Nothing Then Return
        Try
            HeartbeatTimer.Stop()
            HeartbeatTimer.Dispose()
        Catch
        End Try
        HeartbeatTimer = Nothing
    End Sub

    ''' <summary>发送一次心跳。</summary>
    Public Function Heartbeat() As JObject
        If Not IsLoggedIn Then Return Nothing
        Dim Body As New JObject From {
            {"session_id", GuildSessionId},
            {"version", VersionDisplay},
            {"os", Environment.OSVersion.VersionString}
        }
        Dim Json = ApiPost("/api/launcher/heartbeat", Body)
        LastVerified = GetTimeMs()
        SaveToken()
        Return Json
    End Function

    Private SessionIdCache As String = Nothing

    Private ReadOnly Property GuildSessionId As String
        Get
            If SessionIdCache Is Nothing Then SessionIdCache = Guid.NewGuid().ToString("N")
            Return SessionIdCache
        End Get
    End Property

#End Region

#Region "工具"

    ''' <summary>生成 URL 安全的随机串（Base64Url，无填充）。</summary>
    ''' <summary>计算 SHA-256 摘要。</summary>
    Private Function ComputeSha256(Bytes As Byte()) As Byte()
        Using Sha As System.Security.Cryptography.SHA256 = System.Security.Cryptography.SHA256.Create()
            Return Sha.ComputeHash(Bytes)
        End Using
    End Function
    Private Function RandomBase64Url(ByteCount As Integer) As String
        Dim Buffer(ByteCount - 1) As Byte
        Using Rng As RandomNumberGenerator = RandomNumberGenerator.Create()
            Rng.GetBytes(Buffer)
        End Using
        Return Base64UrlEncode(Buffer)
    End Function

    Private Function Base64UrlEncode(Bytes As Byte()) As String
        Return Convert.ToBase64String(Bytes).TrimEnd("="c).Replace("+"c, "-"c).Replace("/"c, "_"c)
    End Function

#End Region

End Module
