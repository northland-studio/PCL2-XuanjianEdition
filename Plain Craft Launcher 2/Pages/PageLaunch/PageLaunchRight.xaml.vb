Imports System.Windows.Input
Imports System.Windows.Media
Imports System.Windows.Threading
Imports Newtonsoft.Json.Linq

Public Class PageLaunchRight
    Implements IRefreshable, IDispatcherUnhandledException

    Private Sub Init() Handles Me.Loaded
        PanBack.ScrollToHome()
        PanLog.Visibility = ModeDebug.ToVisibility
        '快照版提示
        PanHint.Visibility =
            (BuildType <> BuildTypes.Release AndAlso VersionBranchMain = "Official" AndAlso
             CurrentRank < DonationRank.Rank23 AndAlso Not Settings.Get(Of Boolean)("HintSnapshot")).ToVisibility
        '玄剑公会卡片
        Try
            RefreshGuild()
        Catch ex As Exception
            Logger.Warn(ex, "初始化启动页玄剑公会卡片失败")
        End Try
    End Sub

#Region "主页"

    ''' <summary>
    ''' 刷新主页。
    ''' </summary>
    Private Sub Refresh() Handles Me.Loaded
        RunInThread(
        Sub()
            Try
                SyncLock RefreshLock
                    RefreshReal()
                End SyncLock
            Catch ex As Exception
                Logger.Error(ex, "加载 PCL 主页自定义信息失败", If(ModeDebug, LogBehavior.Alert, LogBehavior.Toast))
            End Try
        End Sub)
    End Sub
    Private Sub RefreshReal()
        Dim Content As String = Nothing, Url As String = Nothing
        Select Case Settings.Get(Of Integer)("UiCustomType")
            Case 1
                '加载本地文件
                Logger.Info("主页自定义数据来源：本地文件")
                Content = FileUtils.TryReadAsString(Paths.Base & "PCL\Custom.xaml")
            Case 2
                '联网下载
                Url = Settings.Get(Of String)("UiCustomNet")
            Case 3
                '预设
                Select Case Settings.Get(Of Integer)("UiCustomPreset")
                    Case 0
                        Logger.Info("主页预设：你知道吗")
                        Content = "
                            <local:MyCard Title=""你知道吗？"" Margin=""0,0,0,15"">
                                <TextBlock Margin=""25,38,23,15"" FontSize=""13.5"" IsHitTestVisible=""False"" Text=""{hint}"" TextWrapping=""Wrap"" Foreground=""{DynamicResource ColorBrush1}"" />
                                <local:MyIconButton Height=""22"" Width=""22"" Margin=""9"" VerticalAlignment=""Top"" HorizontalAlignment=""Right"" 
                                    EventType=""刷新主页"" EventData=""/""
                                    Logo=""M512.0 838.3c-80.2 0-153.4-29.3-210.2-77.4l75.5-75.5c11.5-11.5 25.8-22.0 25.8-37.0a27.2 27.2 0 0 0-27.1-27.1H104.0c-27.1 0-27.1 23.9-27.1 27.1v271.9a27.1 27.1 0 0 0 27.1 27.1c15.0 0 27.8-16.6 42.5-31.2l77.9-77.9c76.6 67.7 177.1 108.9 287.4 108.9 221.7 0 404.5-166.0 431.2-380.6h-109.8c-25.9 154.2-159.7 271.9-321.3 271.9zM919.9 76.6c-15.0 0-27.8 16.6-42.5 31.3L799.5 185.8c-76.5-67.7-177.1-108.9-287.4-108.9-221.8 0-404.5 166.1-431.3 380.6H190.6c25.9-154.2 159.7-271.9 321.4-271.9 80.2 0 153.4 29.3 210.1 77.4l-75.5 75.5c-11.6 11.5-25.8 22.0-25.8 37.1a27.2 27.2 0 0 0 27.1 27.1h271.9c27.1 0 27.1-23.9 27.1-27.1V103.8a27.1 27.1 0 0 0-27.1-27.1z"" />
                            </local:MyCard>"
                    Case 1
                        Logger.Info("主页预设：回声洞")
                        Content = "
                            <local:MyCard Title=""回声洞"" Margin=""0,0,0,15"">
                                <TextBlock Margin=""25,38,23,15"" FontSize=""13.5"" IsHitTestVisible=""False"" Text=""{cave}"" TextWrapping=""Wrap"" Foreground=""{DynamicResource ColorBrush1}"" />
                                <local:MyIconButton Height=""22"" Width=""22"" Margin=""9"" VerticalAlignment=""Top"" HorizontalAlignment=""Right"" 
                                    EventType=""刷新主页"" EventData=""/""
                                    Logo=""M512.0 838.3c-80.2 0-153.4-29.3-210.2-77.4l75.5-75.5c11.5-11.5 25.8-22.0 25.8-37.0a27.2 27.2 0 0 0-27.1-27.1H104.0c-27.1 0-27.1 23.9-27.1 27.1v271.9a27.1 27.1 0 0 0 27.1 27.1c15.0 0 27.8-16.6 42.5-31.2l77.9-77.9c76.6 67.7 177.1 108.9 287.4 108.9 221.7 0 404.5-166.0 431.2-380.6h-109.8c-25.9 154.2-159.7 271.9-321.3 271.9zM919.9 76.6c-15.0 0-27.8 16.6-42.5 31.3L799.5 185.8c-76.5-67.7-177.1-108.9-287.4-108.9-221.8 0-404.5 166.1-431.3 380.6H190.6c25.9-154.2 159.7-271.9 321.4-271.9 80.2 0 153.4 29.3 210.1 77.4l-75.5 75.5c-11.6 11.5-25.8 22.0-25.8 37.1a27.2 27.2 0 0 0 27.1 27.1h271.9c27.1 0 27.1-23.9 27.1-27.1V103.8a27.1 27.1 0 0 0-27.1-27.1z"" />
                            </local:MyCard>"
                    Case 2
                        Logger.Info("主页预设：Minecraft 新闻")
                        Url = "https://mcnews.meloong.com"
                    Case 3
                        Logger.Info("主页预设：简单主页")
                        Url = "https://pclhomeplazaoss.lingyunawa.top:26994/d/Homepages/MFn233/Custom.xaml"
                    Case 4
                        Logger.Info("主页预设：每日整合包推荐")
                        Url = "https://pclsub.sodamc.com/"
                    Case 5
                        Logger.Info("主页预设：Minecraft 皮肤推荐")
                        Url = "https://forgepixel.com/pcl_sub_file"
                    Case 6
                        Logger.Info("主页预设：OpenBMCLAPI 仪表盘 Lite")
                        Url = "https://pcl-bmcl.milu.ink/"
                    Case 7
                        Logger.Info("主页预设：主页市场")
                        Url = "https://pclhomeplazaoss.lingyunawa.top:26994/p/Homepages/Homepage.Market/Custom.xaml"
                    Case 8
                        Logger.Info("主页预设：更新日志")
                        Url = "https://pclhomeplazaoss.lingyunawa.top:26994/d/Homepages/Joker2184/UpdateHomepage.xaml"
                    Case 9
                        Logger.Info("主页预设：PCL 新功能说明书")
                        Url = "https://raw.gitcode.com/WForst-Breeze/WhatsNewPCL/raw/main/Custom.xaml"
                    Case 10
                        Logger.Info("主页预设：OpenMCIM Dashboard")
                        Url = "https://files.mcimirror.top/PCL"
                    Case 11
                        Logger.Info("主页预设：杂志主页")
                        Url = "https://gh-proxy.com/https://github.com/Neclyon/Magazine-Homepage-PCL/raw/main/output/Custom.xaml"
                    Case 12
                        Logger.Info("主页预设：PCL GitHub 仪表盘")
                        Url = "https://ddf.pcl-community.top/Custom.xaml"
                    Case 13
                        Logger.Info("主页预设：PCL 更新摘要")
                        Url = "https://raw.gitcode.com/ENC_Euphony/PCL-AI-Summary-HomePage/raw/master/Custom.xaml"
                    Case 14
                        Logger.Info("主页预设：今日新闻热点")
                        Url = "https://pcl.wyc-w.top/index.xaml"
                    Case 15
                        Logger.Info("主页预设：Minecraft 芝士站")
                        Url = "https://mkss-services.awaeric.xyz"
                    Case 16
                        Logger.Info("主页预设：整合包推荐引擎")
                        Url = "https://qawsedrftgyhujiko.fun/pcl2/Custom.xaml"
                    Case 17
                        Logger.Info("主页预设：Bangumi 番剧主页")
                        Url = "https://bangumi.p.kaphia.top"
                    Case 18
                        Logger.Info("主页预设：Bilibili 热门")
                        Url = "https://bilibili.p.kaphia.top"
                    Case 19
                        Logger.Info("主页预设：Music 云音乐热门")
                        Url = "https://cloudmusic.p.kaphia.top"
                    Case 20
                        Logger.Info("主页预设：模组推荐")
                        Url = "https://g-fish.dpdns.org/download/ModPage.xaml"
                    Case 21
                        Logger.Info("主页预设：每日游戏推荐")
                        Url = "https://pcl.xn--9iq209asnop94b.top/download/GamePage.xaml"
                    Case 22
                        Logger.Info("主页预设：Wallpaper 每日壁纸")
                        Url = "https://wallpaper.p.kaphia.top"
                    Case 23
                        Logger.Info("主页预设：Weather 天气预报")
                        Url = "https://weather-p.kaphia.top/{variable:PCLDailyWeatherPage:choose}.xaml"
                    Case 24
                        Logger.Info("主页预设：新一代狗屁王大杂烩主页")
                        Url = "https://end.g-fish.dpdns.org/Custom.xaml"
                End Select
        End Select
        '联网下载
        If Not String.IsNullOrWhiteSpace(Url) Then
            '替换自定义变量与设置
            Url = ArgumentReplace(Url, AddressOf WebUtility.HtmlEncode)
            If Url = Settings.Get(Of String)("CacheSavedPageUrl") AndAlso FileUtils.Exists(PathTemp & "Cache\Custom.xaml") Then
                '缓存可用
                Logger.Info("主页自定义数据来源：联网缓存文件")
                Content = FileUtils.TryReadAsString(PathTemp & "Cache\Custom.xaml")
                '后台更新缓存
                OnlineLoader.Start((Url, False))
            Else
                '缓存不可用
                Logger.Info("主页自定义数据来源：联网全新下载")
                Hint("正在加载主页……")
                RunInUiWait(Sub() LoadContent(Nothing)) '在加载结束前清空页面
                Settings.Set("CacheSavedPageVersion", "")
                OnlineLoader.Start((Url, True)) '下载完成后将会再次触发更新
                Return
            End If
        End If
        '同步到 UI
        RunInUi(Sub() LoadContent(Content))
    End Sub
    Private RefreshLock As New Object

    '联网获取主页文件
    Private OnlineLoader As New LoaderTask(Of (Address As String, ShouldRefresh As Boolean), Integer)("下载主页", AddressOf OnlineLoaderSub) With {.ReloadTimeout = 10 * 60 * 1000}
    Private Sub OnlineLoaderSub(Task As LoaderTask(Of (Address As String, ShouldRefresh As Boolean), Integer))
        Dim Address As String = Task.Input.Address '#3721 中连续触发两次导致内容变化
        Dim ShouldRefresh As Boolean = Task.Input.ShouldRefresh
        Try
            '获取版本校验地址
            Dim VersionAddress As String
            If Address.Contains(".xaml") Then
                VersionAddress = Address.Replace(".xaml", ".xaml.ini")
            Else
                VersionAddress = Address.BeforeFirst("?")
                If Not VersionAddress.EndsWithF("/") Then VersionAddress += "/"
                VersionAddress += "version"
                If Address.Contains("?") Then VersionAddress += "?" & Address.AfterFirst("?")
            End If
            '校验版本
            Dim Version As String = ""
            Try
                Version = NetRequestByClientRetry(VersionAddress)
                If Version.Length > 1000 Then Throw New Exception($"获取的主页版本过长（{Version.Length} 字符）")
                Dim CurrentVersion As String = Settings.Get(Of String)("CacheSavedPageVersion")
                If Version <> "" AndAlso CurrentVersion <> "" AndAlso Version = CurrentVersion Then
                    Logger.Info($"当前缓存的主页已为最新，当前版本：{Version}，检查源：{VersionAddress}")
                    Return
                End If
                Logger.Info($"需要下载联网主页，当前版本：{Version}，检查源：{VersionAddress}")
            Catch exx As Exception
                Logger.Warn(exx, $"联网获取主页版本失败")
                Logger.Info($"无法检查联网主页版本，将直接下载，检查源：{VersionAddress}")
            End Try
            '实际下载
            Dim FileContent As String = NetRequestByClientRetry(Address)
            Logger.Info($"已联网下载主页，内容长度：{FileContent.Length}，来源：{Address}")
            Settings.Set("CacheSavedPageUrl", Address)
            Settings.Set("CacheSavedPageVersion", Version)
            FileUtils.Write(PathTemp & "Cache\Custom.xaml", FileContent)
            '若内容变更则要求刷新
            If LoadedContentHash <> FileContent.GetStableHashCode() AndAlso ShouldRefresh Then Refresh()
        Catch ex As Exception
            Logger.Error(ex, $"下载主页失败（{Address}）", If(ModeDebug, LogBehavior.Alert, LogBehavior.Toast))
        End Try
    End Sub

    ''' <summary>
    ''' 立即强制刷新主页。
    ''' 必须在 UI 线程调用。
    ''' </summary>
    Public Sub ForceRefresh() Implements IRefreshable.Refresh
        Logger.Info("要求强制刷新主页")
        ClearCache()
        '实际的刷新
        If FrmMain.PageCurrent.Page = FormMain.PageType.Launch Then
            PanBack.ScrollToHome()
            Refresh()
        Else
            FrmMain.PageChange(FormMain.PageType.Launch)
        End If
    End Sub

    ''' <summary>
    ''' 清空主页缓存信息。
    ''' </summary>
    Private Sub ClearCache()
        LoadedContentHash = Nothing
        OnlineLoader.Input = ("", True)
        Settings.Set("CacheSavedPageUrl", "")
        Settings.Set("CacheSavedPageVersion", "")
        Logger.Info("已清空主页缓存")
    End Sub

    ''' <summary>
    ''' 从文本内容中加载主页。
    ''' 必须在 UI 线程调用。
    ''' </summary>
    Private Sub LoadContent(Content As String)
        Try
            SyncLock LoadContentLock
                '如果加载目标内容一致则不加载
                Dim Hash = If(Content, "").GetStableHashCode()
                If Hash = LoadedContentHash Then Return
                LoadedContentHash = Hash
                '实际加载内容
                PanCustom.Children.Clear()
                If String.IsNullOrWhiteSpace(Content) Then
                    Logger.Info($"实例化：清空主页 UI，来源为空")
                    Return
                End If
                Dim LoadStartTime As Date = Date.Now
                '修改时应同时修改 PageOtherHelpDetail.Init
                Content = ArgumentReplace(Content, AddressOf StringUtils.XmlEscape)
                Do While Content.Contains("xmlns")
                    Content = Content.RegexReplace("xmlns[^""']*(""|')[^""']*(""|')", "").Replace("xmlns", "") '禁止声明命名空间
                Loop
                Content = "<StackPanel xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:sys=""clr-namespace:System;assembly=mscorlib"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" xmlns:local=""clr-namespace:PCL;assembly=PCL2-XuanjianEdition"" xmlns:core=""clr-namespace:MeloongCore;assembly=MeloongCore"" xmlns:corewpf=""clr-namespace:MeloongCore.Wpf;assembly=MeloongCore.Wpf"">" & Content & "</StackPanel>"
                Logger.Info($"实例化：加载主页 UI 开始，最终内容长度：{Content.Count}")
                PanCustom.Children.Add(GetObjectFromXML(Content))
                '加载计时
                Dim LoadCostTime = (Date.Now - LoadStartTime).Milliseconds
                Logger.Info($"实例化：加载主页 UI 完成，耗时 {LoadCostTime}ms")
                If LoadCostTime > 3000 Then Hint($"主页加载过于缓慢（花费了 {Math.Round(LoadCostTime / 1000, 1)} 秒），请向主页作者反馈此问题，或暂时停止使用该主页")
            End SyncLock
        Catch ex As Exception
            Logger.Warn(ex, $"加载失败的主页内容：{vbCrLf}{Content}")
            OnLoadContentFailed(ex)
        End Try
    End Sub
    ''' <summary>
    ''' 加载主页失败时调用。
    ''' </summary>
    Private Sub OnLoadContentFailed(ex As Exception)
        If ModeDebug OrElse Settings.Get(Of Integer)("UiCustomType") = 1 Then
            Logger.Warn(ex, "加载主页失败")
            If MyMsgBox(If(TypeOf ex Is UnauthorizedAccessException, ex.Message, $"主页内容编写有误，请根据下列错误信息进行检查：{vbCrLf}{ex.GetDisplay(False)}"),
                        "加载主页失败", "重试", "取消") = 1 Then ForceRefresh()
        Else
            Logger.Error(ex, "加载主页失败", LogBehavior.Toast)
        End If
    End Sub
    ''' <summary>
    ''' 捕获主页在 Measure 和 Arrange 阶段抛出的异常。
    ''' </summary>
    Private Sub DispatcherUnhandledException(sender As Object, e As DispatcherUnhandledExceptionEventArgs) Implements IDispatcherUnhandledException.DispatcherUnhandledException
        If TypeOf e.Exception IsNot Markup.XamlParseException Then Return
        e.Handled = True
        LoadContent(Nothing)
        OnLoadContentFailed(e.Exception)
    End Sub

    Private LoadedContentHash As ULong? = Nothing
    Private LoadContentLock As New Object

#End Region

#Region "玄剑公会"

    Private GuildProjectionQuery As String = ""

    ''' <summary>刷新玄剑公会的四张卡片（账号与在线、更新提醒、玄剑姬、投影库）。可在任意线程调用。</summary>
    Public Sub RefreshGuild()
        Try
            ModGuild.LoadStateOnce()
        Catch ex As Exception
            Logger.Warn(ex, "读取玄剑账号本地状态失败")
        End Try
        If Not ModGuild.IsLoggedIn Then
            RunInUi(Sub()
                        LabGlName.Text = "未登录玄剑账号"
                        LabGlInfo.Text = "登录后可以使用公会知识库与投影库。"
                        LabGlOnline.Text = ""
                        LabGlUpdates.Text = "登录后可查看公告、日报与 Wiki 更新。"
                        PanGlUpdates.Children.Clear()
                    End Sub)
            Return
        End If
        RunInNewThread(
            Sub()
                Dim Snapshot = ModGuildData.LoadAccountSnapshot()
                Dim Rows = ModGuildData.LoadUpdates()
                RunInUi(Sub() RenderGuildAccount(Snapshot, Rows))
                LoadGuildProjections(GuildProjectionQuery)
            End Sub, "GuildLaunchRefresh", ThreadPriority.BelowNormal)
    End Sub

    Private Sub RenderGuildAccount(Snapshot As ModGuildData.AccountSnapshot, Rows As List(Of ModGuildData.UpdateRow))
        LabGlName.Text = If(String.IsNullOrEmpty(Snapshot.Name), "玄剑账号", Snapshot.Name)
        LabGlInfo.Text = ModGuildData.AccountLines(Snapshot)
        LabGlOnline.Text = ModGuildData.OnlineText(Snapshot)

        If Rows Is Nothing OrElse Rows.Count = 0 Then
            LabGlUpdates.Text = "读取更新提醒失败，请稍后重试。"
            PanGlUpdates.Children.Clear()
            Return
        End If
        LabGlUpdates.Text = "最近 7 天："
        PanGlUpdates.Children.Clear()
        Dim BtnRow As New StackPanel With {
            .Orientation = Orientation.Horizontal,
            .Margin = New Thickness(0, 6, 0, 0)
        }
        For Each Row In Rows
            PanGlUpdates.Children.Add(New TextBlock With {
                .Text = $"{Row.Label}：{Row.Count} 条",
                .FontSize = 12.5,
                .Margin = New Thickness(0, 2, 0, 0)
            })
            If Row.Count > 0 Then
                BtnRow.Children.Add(GuildLinkButton($"{Row.Label}（{Row.Count}）", Row.Url))
            End If
        Next
        If BtnRow.Children.Count > 0 Then PanGlUpdates.Children.Add(BtnRow)
    End Sub

    Private Function GuildLinkButton(Text As String, Url As String) As Button
        Dim Btn As New Button With {
            .Content = Text,
            .Height = 28,
            .Padding = New Thickness(10, 0, 10, 0),
            .Margin = New Thickness(0, 0, 6, 0),
            .FontSize = 12,
            .Cursor = Cursors.Hand
        }
        Btn.SetResourceReference(Control.BackgroundProperty, "ColorBrush7")
        Btn.SetResourceReference(Control.ForegroundProperty, "ColorBrush1")
        AddHandler Btn.Click, Sub(sender As Object, e As RoutedEventArgs) OpenWebsite(Url)
        Return Btn
    End Function

    '玄剑姬
    Private Sub BtnGlAsk_Click(sender As Object, e As MouseButtonEventArgs)
        Dim Question = If(TxtGlAsk.Text, "").Trim()
        If Question = "" Then
            Hint("请先输入要提问的内容", HintType.Red)
            TxtGlAsk.Focus()
            Return
        End If
        If Not BtnGlAsk.IsEnabled Then Return
        BtnGlAsk.IsEnabled = False
        LabGlAnswer.Text = "玄剑姬正在查阅公会资料……"
        PanGlSources.Children.Clear()
        RunInNewThread(
            Sub()
                Try
                    Dim Json = ModGuild.Ask(Question)
                    Dim Ok As Boolean = Json IsNot Nothing AndAlso Json.Value(Of Boolean?)("ok") = True
                    RunInUi(
                        Sub()
                            If Ok Then
                                LabGlAnswer.Text = If(Json.Value(Of String)("answer"), "（没有收到回答内容）")
                                RenderGuildSources(Json)
                            Else
                                LabGlAnswer.Text = GuildFriendlyError(If(Json Is Nothing, Nothing, Json.Value(Of String)("error")))
                            End If
                        End Sub)
                Catch ex As Exception
                    Logger.Warn(ex, "玄剑姬提问失败")
                    RunInUi(Sub() LabGlAnswer.Text = GuildFriendlyError(ex.Message))
                Finally
                    RunInUi(Sub() BtnGlAsk.IsEnabled = True)
                End Try
            End Sub, "GuildLaunchAsk", ThreadPriority.Normal)
    End Sub

    Private Sub RenderGuildSources(Json As Newtonsoft.Json.Linq.JObject)
        Dim Sources = TryCast(Json("sources"), Newtonsoft.Json.Linq.JArray)
        If Sources Is Nothing Then Return
        For Each Source In Sources
            Dim Obj = TryCast(Source, Newtonsoft.Json.Linq.JObject)
            If Obj Is Nothing Then Continue For
            Dim TitleText = If(Obj.Value(Of String)("title"), "参考资料")
            Dim Url = Obj.Value(Of String)("url")
            If String.IsNullOrEmpty(Url) Then
                PanGlSources.Children.Add(New TextBlock With {
                    .Text = "· " & TitleText,
                    .FontSize = 12,
                    .Margin = New Thickness(0, 2, 0, 0)
                })
            Else
                PanGlSources.Children.Add(GuildLinkButton(TitleText, If(Url.StartsWith("http"), Url, ModGuild.GuildSite & Url)))
            End If
        Next
    End Sub

    Private Function GuildFriendlyError(Raw As String) As String
        If String.IsNullOrEmpty(Raw) Then Return "提问失败，请稍后重试。"
        If Raw.Contains("Insufficient Balance") OrElse Raw.Contains("额度") Then
            Return "玄剑姬暂时不可用：服务端模型额度不足，请联系公会管理员充值后再试。"
        End If
        If Raw.Contains("rate_limited") Then Return "提问太频繁了，请等一会儿再试。"
        If Raw.Contains("服务暂时不可用") Then Return "玄剑姬暂时不可用，请稍后再试。"
        Dim Clean = Raw.Split(New String() {vbCrLf, vbLf}, StringSplitOptions.None)(0)
        If Clean.Length > 120 Then Clean = Clean.Substring(0, 120) & "……"
        Return "提问失败：" & Clean
    End Function

    '投影库
    Private Sub BtnGlProj_Click(sender As Object, e As MouseButtonEventArgs)
        GuildProjectionQuery = If(TxtGlProj.Text, "").Trim()
        LabGlProj.Text = "正在搜索……"
        PanGlProj.Children.Clear()
        RunInNewThread(Sub() LoadGuildProjections(GuildProjectionQuery), "GuildLaunchProj", ThreadPriority.Normal)
    End Sub

    Private Sub LoadGuildProjections(Query As String)
        Dim Total As Integer = 0
        Dim Items = ModGuildData.LoadProjections(Query, Total)
        '启动页只展示最新的 4 条，避免主页过长
        Dim Shown As New List(Of Newtonsoft.Json.Linq.JObject)
        If Items IsNot Nothing Then
            For Each Item In Items
                If Shown.Count >= 4 Then Exit For
                Shown.Add(Item)
            Next
        End If
        RunInUi(Sub() RenderGuildProjections(Shown, Total, Items Is Nothing OrElse Items.Count = 0))
    End Sub

    Private Sub RenderGuildProjections(Items As List(Of Newtonsoft.Json.Linq.JObject), Total As Integer, Empty As Boolean)
        PanGlProj.Children.Clear()
        If Empty Then
            LabGlProj.Text = If(String.IsNullOrEmpty(GuildProjectionQuery), "投影库暂时没有内容。", "没有搜到匹配的投影。")
            Return
        End If
        LabGlProj.Text = $"共 {Total} 个投影，显示最新 {Items.Count} 个（完整列表见「玄剑 → 投影库」）："
        For Each Item In Items
            PanGlProj.Children.Add(MakeGuildProjectionRow(Item))
        Next
    End Sub

    Private Function MakeGuildProjectionRow(Item As Newtonsoft.Json.Linq.JObject) As FrameworkElement
        Dim Row As New Grid With {
            .Margin = New Thickness(0, 3, 0, 3),
            .MinHeight = 40
        }
        Row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
        Row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})

        Dim Info As New StackPanel
        Info.Children.Add(New TextBlock With {
            .Text = ModGuildData.ProjectionTitle(Item),
            .FontSize = 13,
            .FontWeight = FontWeights.SemiBold
        })
        Dim Meta As New TextBlock With {
            .Text = ModGuildData.ProjectionMetaText(Item),
            .FontSize = 11,
            .TextTrimming = TextTrimming.CharacterEllipsis
        }
        Meta.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush2")
        Info.Children.Add(Meta)
        Grid.SetColumn(Info, 0)
        Row.Children.Add(Info)

        Dim Btn As New Button With {
            .Content = "下载",
            .Height = 28,
            .Padding = New Thickness(12, 0, 12, 0),
            .FontSize = 12,
            .Cursor = Cursors.Hand,
            .VerticalAlignment = VerticalAlignment.Center
        }
        Btn.SetResourceReference(Control.BackgroundProperty, "ColorBrush7")
        Btn.SetResourceReference(Control.ForegroundProperty, "ColorBrush1")
        Dim Id = Item.Value(Of Integer?)("id")
        Dim TitleText = ModGuildData.ProjectionTitle(Item)
        AddHandler Btn.Click, Sub(sender As Object, e As RoutedEventArgs) DownloadGuildProjection(Id, TitleText, Btn)
        Grid.SetColumn(Btn, 1)
        Row.Children.Add(Btn)
        Return Row
    End Function

    Private Sub DownloadGuildProjection(Id As Integer?, Title As String, Btn As Button)
        If Id Is Nothing Then Return
        Btn.IsEnabled = False
        Btn.Content = "获取中……"
        RunInNewThread(
            Sub()
                Try
                    Dim LocalPath = ModGuildData.DownloadProjection(Id, Title)
                    RunInUi(
                        Sub()
                            Btn.Content = "已下载"
                            Hint($"已保存到 {LocalPath}", HintType.Green)
                        End Sub)
                Catch ex As Exception
                    Logger.Warn(ex, "下载公会投影失败")
                    RunInUi(
                        Sub()
                            Btn.Content = "下载"
                            Btn.IsEnabled = True
                            Hint("下载失败：" & ex.Message, HintType.Red)
                        End Sub)
                End Try
            End Sub, "GuildLaunchDownload", ThreadPriority.Normal)
    End Sub

#End Region

End Class
