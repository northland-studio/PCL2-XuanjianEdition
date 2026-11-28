Imports System.IO
Imports System.Linq
Imports Newtonsoft.Json.Linq

''' <summary>
''' 玄剑公会数据的读取与格式化。
''' 启动页卡片与「玄剑」页共用这里的实现，保证两处口径一致。
''' </summary>
Public Module ModGuildData

    ''' <summary>账号与在线快照。</summary>
    Public Class AccountSnapshot
        Public ReadOk As Boolean = False
        Public ErrorText As String = "尚未登录。"
        Public Name As String = ""
        Public GameId As String = ""
        Public Title As String = ""
        Public Contribution As Decimal?
        Public MemberText As String = ""
        Public TasksText As String = ""
        Public OnlineLauncher As Integer = 0
        Public OnlineGame As Integer = 0
        Public WindowMinutes As Integer = 15
    End Class

    ''' <summary>一条更新提醒。</summary>
    Public Class UpdateRow
        Public Label As String = ""
        Public Count As Integer = 0
        Public Url As String = ""
    End Class

#Region "账号与在线"

    ''' <summary>读取账号资料、任务三态与在线人数。失败时返回 ReadOk=False 的快照。</summary>
    Public Function LoadAccountSnapshot() As AccountSnapshot
        Dim Snapshot As New AccountSnapshot
        Try
            Dim Json = ModGuild.ApiGet("/api/launcher/profile")
            If Json Is Nothing Then Throw New Exception("没有收到账号数据")
            Dim User = TryCast(Json("user"), JObject)
            If User Is Nothing Then Throw New Exception("账号数据格式异常")
            Dim Member = TryCast(Json("member"), JObject)
            Dim Tasks = TryCast(Json("tasks"), JObject)
            Dim Online = TryCast(Json("online"), JObject)
            Snapshot.Name = If(User.Value(Of String)("nickname"), User.Value(Of String)("username"))
            Snapshot.GameId = User.Value(Of String)("game_id")
            Snapshot.Title = User.Value(Of String)("title")
            Snapshot.Contribution = User.Value(Of Decimal?)("contribution")
            Dim IsMem As Boolean = Member IsNot Nothing AndAlso Member.Value(Of Boolean?)("is_member") = True
            Snapshot.MemberText = MemberStatusText(IsMem, If(Member Is Nothing, "", Member.Value(Of String)("reason")))
            If Tasks IsNot Nothing Then
                Snapshot.TasksText =
                    $"进行中 {CInt(If(Tasks.Value(Of Integer?)("pending"), 0))} / 已完成 {CInt(If(Tasks.Value(Of Integer?)("completed"), 0))} / 可领取 {CInt(If(Tasks.Value(Of Integer?)("available"), 0))}"
            End If
            If Online IsNot Nothing Then
                Snapshot.OnlineLauncher = CInt(If(Online.Value(Of Integer?)("launcher"), 0))
                Snapshot.OnlineGame = CInt(If(Online.Value(Of Integer?)("game"), 0))
                Snapshot.WindowMinutes = CInt(If(Online.Value(Of Integer?)("window_minutes"), 15))
            End If
            Snapshot.ReadOk = True
        Catch ex As Exception
            Logger.Warn(ex, "读取玄剑账号快照失败")
            Snapshot.ReadOk = False
            Snapshot.ErrorText = "无法读取玄剑账号信息，请检查网络后重试。"
        End Try
        Return Snapshot
    End Function

    ''' <summary>账号卡的多行文本。</summary>
    Public Function AccountLines(Snapshot As AccountSnapshot) As String
        If Snapshot Is Nothing Then Return "尚未登录。"
        If Not Snapshot.ReadOk Then Return Snapshot.ErrorText
        Dim Lines As New List(Of String)
        Lines.Add($"游戏 ID：{If(String.IsNullOrEmpty(Snapshot.GameId), "未绑定", Snapshot.GameId)}")
        If Not String.IsNullOrEmpty(Snapshot.Title) Then Lines.Add($"当前头衔：{Snapshot.Title}")
        If Snapshot.Contribution.HasValue Then Lines.Add($"累计贡献点：{Snapshot.Contribution.Value:0.##}")
        Lines.Add($"成员状态：{Snapshot.MemberText}")
        If Not String.IsNullOrEmpty(Snapshot.TasksText) Then Lines.Add("任务：" & Snapshot.TasksText)
        Return String.Join(vbCrLf, Lines)
    End Function

    ''' <summary>在线情况的多行文本。</summary>
    Public Function OnlineText(Snapshot As AccountSnapshot) As String
        If Snapshot Is Nothing OrElse Not Snapshot.ReadOk Then Return "在线数据暂不可用。"
        Return $"启动器在线：{Snapshot.OnlineLauncher} 人{vbCrLf}" &
               $"游戏内在线：{Snapshot.OnlineGame} 人{vbCrLf}" &
               $"统计窗口：最近 {Snapshot.WindowMinutes} 分钟有心跳的账号"
    End Function

    ''' <summary>成员状态的中文说明。</summary>
    Public Function MemberStatusText(IsMember As Boolean, Reason As String) As String
        If IsMember Then Return "公会成员（已绑定游戏 ID）"
        Select Case Reason
            Case "frozen"
                Return "账号已被冻结"
            Case "no_game_id"
                Return "未绑定游戏 ID，不计为公会成员"
            Case "not_found"
                Return "账号不存在"
            Case Else
                Return "非公会成员"
        End Select
    End Function

#End Region

#Region "更新提醒"

    ''' <summary>读取最近 7 天内需要关注的更新。</summary>
    Public Function LoadUpdates() As List(Of UpdateRow)
        Dim Rows As New List(Of UpdateRow)
        Try
            Dim Json = ModGuild.LoadSync()
            If Json Is Nothing Then Return Rows
            Rows.Add(MakeRow("公告", TryCast(Json("announcements"), JObject), "/announcements"))
            Rows.Add(MakeRow("公会日报", TryCast(Json("dailies"), JObject), "/posts?type=daily"))
            Rows.Add(MakeRow("决策公示", TryCast(Json("decisions"), JObject), "/posts?type=decision"))
            Rows.Add(MakeRow("Wiki 词条更新", TryCast(Json("wiki"), JObject), "/wiki"))
            Dim Notifications = TryCast(Json("notifications"), JObject)
            If Notifications IsNot Nothing Then
                Rows.Add(New UpdateRow With {
                    .Label = "站内未读通知",
                    .Count = CInt(If(Notifications.Value(Of Integer?)("unread"), 0)),
                    .Url = ModGuild.GuildSite & "/notifications"
                })
            End If
        Catch ex As Exception
            Logger.Warn(ex, "读取玄剑更新提醒失败")
        End Try
        Return Rows
    End Function

    Private Function MakeRow(Label As String, Node As JObject, Path As String) As UpdateRow
        Return New UpdateRow With {
            .Label = Label,
            .Count = If(Node Is Nothing, 0, CInt(If(Node.Value(Of Integer?)("count"), 0))),
            .Url = ModGuild.GuildSite & Path
        }
    End Function

    ''' <summary>单行摘要，例如「最近 7 天：公告 0 条 · 公会日报 0 条 · Wiki 词条更新 8 条」。</summary>
    Public Function UpdatesSummary(Rows As List(Of UpdateRow)) As String
        If Rows Is Nothing OrElse Rows.Count = 0 Then Return "暂无更新提醒。"
        Dim Parts As New List(Of String)
        For Each Row In Rows
            Parts.Add($"{Row.Label} {Row.Count} 条")
        Next
        Return "最近 7 天：" & String.Join(" · ", Parts)
    End Function

    ''' <summary>未读合计，用于红点。</summary>
    Public Function UnreadTotal(Rows As List(Of UpdateRow)) As Integer
        Dim Total As Integer = 0
        If Rows Is Nothing Then Return Total
        For Each Row In Rows
            Total += Row.Count
        Next
        Return Total
    End Function

#End Region

#Region "投影库"

    ''' <summary>读取投影列表，Total 返回总数。</summary>
    Public Function LoadProjections(Query As String, ByRef Total As Integer) As List(Of JObject)
        Dim Result As New List(Of JObject)
        Total = 0
        Try
            Dim Path = "/api/projections?limit=12"
            If Not String.IsNullOrEmpty(Query) Then Path &= "&q=" & Uri.EscapeDataString(Query)
            Dim Json = ModGuild.ApiGet(Path)
            If Json Is Nothing Then Return Result
            Total = CInt(If(Json.Value(Of Integer?)("total"), 0))
            Dim Items = TryCast(Json("projections"), JArray)
            If Items Is Nothing Then Return Result
            For Each Item In Items
                Dim Obj = TryCast(Item, JObject)
                If Obj IsNot Nothing Then Result.Add(Obj)
            Next
        Catch ex As Exception
            Logger.Warn(ex, "读取公会投影库失败")
        End Try
        Return Result
    End Function

    ''' <summary>投影条目的标题。</summary>
    Public Function ProjectionTitle(Item As JObject) As String
        If Item Is Nothing Then Return "未命名投影"
        Return If(Item.Value(Of String)("title"), "未命名投影")
    End Function

    ''' <summary>投影条目的副标题，例如「#70 · 沐曦 · 下载 2 次 · 建筑」。</summary>
    Public Function ProjectionMetaText(Item As JObject) As String
        If Item Is Nothing Then Return ""
        Dim Id = Item.Value(Of Integer?)("id")
        Dim Author = If(Item.Value(Of String)("author_nickname"), Item.Value(Of String)("author_username"))
        Dim Downloads = CInt(If(Item.Value(Of Integer?)("downloads"), 0))
        Dim Tags = TryCast(Item("tags"), JArray)
        Dim TagText = If(Tags Is Nothing, "", String.Join(" / ", Tags.Select(Function(T) T.ToString())))
        Return $"#{Id} · {Author} · 下载 {Downloads} 次" & If(String.IsNullOrEmpty(TagText), "", " · " & TagText)
    End Function

    ''' <summary>
    ''' 投影保存目录：跟随当前选中版本的隔离目录（与 mods 一致），
    ''' 即版本隔离开启时为 versions\&lt;版本&gt;\schematics，否则为 .minecraft\schematics。
    ''' </summary>
    Public Function SchematicsFolder() As String
        Dim Root As String = Nothing
        Try
            Dim Instance As McInstance = McInstanceSelected
            If Instance IsNot Nothing Then Root = Instance.PathIndie
        Catch ex As Exception
            Logger.Warn(ex, "读取当前版本的隔离目录失败")
        End Try
        If String.IsNullOrEmpty(Root) Then
            Try
                Root = McFolderSelected
            Catch ex As Exception
                Logger.Warn(ex, "读取当前 Minecraft 文件夹失败")
            End Try
        End If
        If String.IsNullOrEmpty(Root) Then
            Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft")
        End If
        Dim Folder = Path.Combine(Root, "schematics")
        If Not Directory.Exists(Folder) Then Directory.CreateDirectory(Folder)
        Return Folder
    End Function

    ''' <summary>把投影标题转成安全的文件名。</summary>
    Public Function SafeFileName(Name As String) As String
        If String.IsNullOrEmpty(Name) Then Return "projection"
        Return String.Join("_", Name.Split(Path.GetInvalidFileNameChars()))
    End Function

    ''' <summary>下载一个投影到 schematics 目录，返回本地路径。</summary>
    Public Function DownloadProjection(Id As Integer?, Title As String) As String
        If Id Is Nothing Then Throw New Exception("投影编号缺失")
        Dim Json = ModGuild.ApiPost($"/api/projections/{Id}/download", New JObject)
        Dim Url = If(Json Is Nothing, Nothing, Json.Value(Of String)("url"))
        If String.IsNullOrEmpty(Url) Then Throw New Exception("没有拿到下载地址")
        Dim LocalPath = Path.Combine(SchematicsFolder(), SafeFileName(Title) & ".litematic")
        NetDownloadByLoader({Url}, LocalPath)
        Return LocalPath
    End Function

#End Region

End Module
