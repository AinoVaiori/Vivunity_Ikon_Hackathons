return await App.Run(args);

public record SessionIdentity(string InstanceKey = "vivunity-global");
public record ClientParameters(string Name = "hacker");

[App]
public partial class VivunityApp(IApp<SessionIdentity, ClientParameters> app)
{
    private UI UI { get; } = new(app, new Theme());

    private readonly Reactive<Dictionary<Guid, VivUser>> _users = new(new Dictionary<Guid, VivUser>());
    private readonly Reactive<Dictionary<Guid, Profile>> _profiles = new(new Dictionary<Guid, Profile>());
    private readonly Reactive<Dictionary<Guid, Team>> _teams = new(new Dictionary<Guid, Team>());
    private readonly Reactive<Dictionary<Guid, Hackathon>> _hackathons = new(new Dictionary<Guid, Hackathon>());
    private readonly Reactive<List<TeamMember>> _teamMembers = new([]);
    private readonly Reactive<List<TeamInvitation>> _invitations = new([]);
    private readonly ClientReactive<List<UserMatch>> _matches = new([]);
    private readonly Reactive<List<Submission>> _submissions = new([]);
    private readonly Reactive<List<JudgingCriterion>> _criteria = new([]);
    private readonly Reactive<List<SubmissionScore>> _scores = new([]);
    private readonly Reactive<List<HackathonJudge>> _judges = new([]);
    private readonly Reactive<List<(Guid UserId, Guid HackathonId)>> _organisers = new([]);
    private readonly Reactive<List<ParticipantApplication>> _participantApps = new([]);

    private readonly ClientReactive<List<DirectMessage>> _activeMessages = new([]);
    private readonly ClientReactive<List<OrganiserChatMessage>> _organiserChats = new([]);
    private readonly ClientReactive<List<TeamChatMessage>> _teamChats = new([]);
    private readonly Reactive<List<TeamMemberRating>> _teamRatings = new([]);
    private readonly Reactive<List<HackathonFeedback>> _feedbacks = new([]);
    private readonly Reactive<List<Badge>> _badges = new([]);
    private readonly Reactive<List<UserBadge>> _userBadges = new([]);
    private readonly Reactive<List<CheckIn>> _checkins = new([]);
    private readonly Reactive<List<AdminInvite>> _adminInvites = new([]);

    private readonly ClientReactive<VivPage> _page = new(VivPage.Landing);
    private readonly ClientReactive<VivPage> _previousPage = new(VivPage.Landing);
    private readonly System.Collections.Concurrent.ConcurrentDictionary<int, int> _navSyncDepth = new();
    private readonly ClientReactive<Guid?> _currentUserId = new(null);
    private readonly ClientReactive<Guid?> _viewingUserId = new(null);
    private readonly ClientReactive<Guid?> _activeHackathonId = new(null);
    private readonly ClientReactive<Guid?> _activeTeamId = new(null);
    private readonly ClientReactive<Guid?> _messagingPartnerId = new(null);
    private readonly ClientReactive<string> _matchFilter = new("all");
    private readonly ClientReactive<string> _organiserInput = new("");
    private readonly ClientReactive<string> _teamChatInput = new("");
    private readonly ClientReactive<List<ViviMessage>> _viviChat = new([]);
    private readonly ClientReactive<string> _viviInput = new("");
    private readonly ClientReactive<bool> _viviThinking = new(false);
    private readonly ClientReactive<string> _currentTheme = new(Constants.LightTheme);

    private readonly Reactive<bool> _isBusy = new(false);
    private readonly Reactive<string> _statusLine = new("");

    public async Task Main()
    {
        await InitializeStorageAsync();
        await LoadCoreDataAsync();

        app.ClientJoinedAsync += OnClientJoinedAsync;
        app.Navigation.PathChangedAsync += OnPathChangedAsync;

        UI.Root([Page.Default], content: RenderUI);
    }

    private async Task OnClientJoinedAsync(ClientJoinedEventArgs args)
    {
        if (!string.IsNullOrEmpty(args.ClientContext.Theme))
        {
            _currentTheme.Value =
                args.ClientContext.Theme == Constants.DarkTheme
                    ? Constants.DarkTheme
                    : Constants.LightTheme;
        }

        var initial = ParsePath(args.ClientContext.InitialPath);

        if (initial is { } page)
        {
            _page.Value = page;
        }

        var userId = args.ClientContext.UserId;

        if (string.IsNullOrEmpty(userId))
        {
            _currentUserId.Value = null;
            return;
        }

        var name =
            string.IsNullOrEmpty(args.ClientContext.Description)
                ? "Anonymous"
                : args.ClientContext.Description;

        var uid = await EnsureUserAsync(userId, name);
        _currentUserId.Value = uid;
    }

    private Task OnPathChangedAsync(NavigationPathChangedEventArgs args)
    {
        if (_navSyncDepth.TryGetValue(args.ClientContext.SessionId, out var depth) && depth > 0)
        {
            return Task.CompletedTask;
        }

        using var _ = ReactiveScope.Use(new ClientScope(args.ClientContext.SessionId));

        var page = ParsePath(args.Path);

        if (page is { } p && p != _page.Value)
        {
            _previousPage.Value = _page.Value;
            _page.Value = p;
        }

        return Task.CompletedTask;
    }

    private async Task ToggleThemeAsync()
    {
        var next = _currentTheme.Value == Constants.DarkTheme ? Constants.LightTheme : Constants.DarkTheme;
        if (await ClientFunctions.SetThemeAsync(next))
        {
            _currentTheme.Value = next;
        }
    }

    private void RenderUI(UIView view)
    {
        if (!IsAuthenticated)
        {
            view.Column(["min-h-screen bg-[--bg-background]"], content: view =>
            {
                RenderPublicHeader(view);

                view.Column(["flex-1 min-h-screen overflow-auto"], content: view =>
                {
                    RenderCurrentPage(view);
                });
            });

            return;
        }

        view.Row(["min-h-screen bg-[--bg-background]"], content: view =>
        {
            RenderSidebar(view);

            view.Column(["flex-1 min-h-screen overflow-auto"], content: view =>
            {
                RenderCurrentPage(view);
            });
        });
    }
    private void RenderCurrentPage(UIView view)
    {
        switch (_page.Value)
        {
            case VivPage.Landing: RenderLandingPage(view); break;
            case VivPage.Profile: RenderProfilePage(view); break;
            case VivPage.Matches: RenderMatchesPage(view); break;
            case VivPage.Hackathons: RenderHackathonListPage(view); break;
            case VivPage.HackathonDetail: RenderHackathonDetailPage(view); break;
            case VivPage.Messages: RenderMessagesPage(view); break;
            case VivPage.Dashboard: RenderDashboardPage(view); break;
            case VivPage.TeamRoom: RenderTeamRoomPage(view); break;
            case VivPage.Submission: RenderSubmissionPage(view); break;
            case VivPage.Judging: RenderJudgingPage(view); break;
            case VivPage.Organiser: RenderOrganiserPage(view); break;
            case VivPage.Admin: RenderAdminPage(view); break;
            case VivPage.Vivi: RenderViviPage(view); break;
            case VivPage.Faq: RenderFaqPage(view); break;
            case VivPage.Privacy: RenderPrivacyPage(view); break;
            case VivPage.Terms: RenderTermsPage(view); break;
        }

        if (!string.IsNullOrEmpty(_statusLine.Value))
        {
            view.Text(
                ["text-xs text-[--text-tertiary] italic px-6 py-2"],
                _statusLine.Value
            );
        }
    }
    

    private void SetStatus(string text) => _statusLine.Value = text;

    private void NavigateTo(VivPage page)
    {
        if (page == VivPage.Profile)
        {
            _viewingUserId.Value = null;
        }

        if (_page.Value != page)
        {
            _previousPage.Value = _page.Value;
        }

        _page.Value = page;
        _ = PushPathAsync(page);
    }

    private async Task PushPathAsync(VivPage page)
    {
        var path = PageToPath(page);
        var clientId = ReactiveScope.ClientId;
        _navSyncDepth.AddOrUpdate(clientId, 1, (_, v) => v + 1);
        try
        {
            await ClientFunctions.SetUrlAsync(clientId, path);
        }
        catch (Exception ex)
        {
            Log.Instance.Warning($"SetUrlAsync failed: {ex.Message}");
        }
        finally
        {
            _navSyncDepth.AddOrUpdate(clientId, 0, (_, v) => Math.Max(0, v - 1));
        }
    }

    private static string PageToPath(VivPage page) => page switch
    {
        VivPage.Landing         => "/",
        VivPage.Profile         => "/profile",
        VivPage.Matches         => "/matches",
        VivPage.Hackathons      => "/hackathons",
        VivPage.HackathonDetail => "/hackathons",
        VivPage.Messages        => "/messages",
        VivPage.Dashboard       => "/dashboard",
        VivPage.TeamRoom        => "/team",
        VivPage.Submission      => "/submission",
        VivPage.Judging         => "/judging",
        VivPage.Organiser       => "/organiser",
        VivPage.Admin           => "/admin",
        VivPage.Vivi            => "/vivi",
        VivPage.Faq             => "/faq",
        VivPage.Privacy         => "/privacy",
        VivPage.Terms           => "/terms",
        _                       => "/"
    };

    private static VivPage? ParsePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return VivPage.Landing;
        }

        var q = path.IndexOf('?');
        if (q >= 0) { path = path[..q]; }

        var segment = path.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";

        return segment.ToLowerInvariant() switch
        {
            "" or "home" or "landing" => VivPage.Landing,
            "profile"                 => VivPage.Profile,
            "matches"                 => VivPage.Matches,
            "hackathons"              => VivPage.Hackathons,
            "messages"                => VivPage.Messages,
            "dashboard"               => VivPage.Dashboard,
            "team" or "team-room"     => VivPage.TeamRoom,
            "submission"              => VivPage.Submission,
            "judging"                 => VivPage.Judging,
            "organiser" or "organizer" or "manage" => VivPage.Organiser,
            "admin"                   => VivPage.Admin,
            "vivi" or "chat" or "agent" => VivPage.Vivi,
            "faq"                     => VivPage.Faq,
            "privacy"                 => VivPage.Privacy,
            "terms"                   => VivPage.Terms,
            _                         => VivPage.Landing
        };
    }

    private Profile? CurrentProfile =>
        _currentUserId.Value is { } uid && _profiles.Value.TryGetValue(uid, out var p) ? p : null;

    private VivUser? CurrentUser =>
        _currentUserId.Value is { } uid && _users.Value.TryGetValue(uid, out var u) ? u : null;
    private bool IsAuthenticated => _currentUserId.Value is not null;

    private UserRole CurrentRole => CurrentUser?.Role ?? UserRole.Participant;
    private bool IsOrganiser => CurrentRole is UserRole.Organiser or UserRole.Admin;
    private bool IsAdmin => CurrentRole == UserRole.Admin;
}
