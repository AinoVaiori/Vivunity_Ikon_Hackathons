public partial class VivunityApp
{
    private readonly ClientReactive<Guid?> _editingSubId = new(null);
    private readonly ClientReactive<string> _subTitle = new("");
    private readonly ClientReactive<string> _subDesc = new("");
    private readonly ClientReactive<string> _subLinks = new("");

    private void RenderSubmissionPage(UIView view)
    {
        view.Column(["flex-1 p-6 max-w-[800px] mx-auto gap-6 w-full"], content: view =>
        {
            view.Text(["text-2xl font-bold"], "Submit project");

            if (_activeHackathonId.Value is not { } hackId)
            {
                view.Text(["text-sm text-[--text-tertiary]"], "Select a hackathon first");
                return;
            }

            view.Column(["bg-[--bg-card] border border-[--border-secondary] rounded-xl p-5 gap-4"], content: view =>
            {
                view.Field("Title", _subTitle.Value, "Project name",
                    onValueChange: async v => { _subTitle.Value = v; });

                view.FieldArea("Description", _subDesc.Value,
                    "What did you build? How does it work? What's novel about it?",
                    onValueChange: async v => { _subDesc.Value = v; });

                view.Field("Links (comma-separated)", _subLinks.Value,
                    "https://github.com/..., https://demo.example.com",
                    onValueChange: async v => { _subLinks.Value = v; });

                view.Row(["gap-3 mt-2"], content: view =>
                {
                    view.Button([Button.OutlineMd], "Save as draft",
                        onClick: async () => await SaveCurrentSubAsync(hackId, SubmissionStatus.Draft));
                    view.Button([Button.PrimaryMd], "Submit",
                        onClick: async () => await SaveCurrentSubAsync(hackId, SubmissionStatus.Submitted));
                });
            });

            if (_currentUserId.Value is { } uid)
            {
                var mine = _submissions.Value.Where(s => s.UserId == uid && s.HackathonId == hackId).ToList();
                if (mine.Count > 0)
                {
                    view.Column(["bg-[--bg-card] border border-[--border-secondary] rounded-xl p-5 gap-2"], content: view =>
                    {
                        view.Text(["text-sm font-semibold"], "Your submissions");
                        foreach (var s in mine)
                        {
                            view.Row(["items-center justify-between py-2 border-b border-[--border-tertiary] last:border-0"], content: view =>
                            {
                                view.Column(["gap-0.5"], content: v =>
                                {
                                    v.Text(["text-sm font-medium"], s.Title);
                                    v.Text(["text-xs text-[--text-tertiary]"], s.Status.ToString());
                                });
                            });
                        }
                    });
                }
            }
        });
    }

    private async Task SaveCurrentSubAsync(Guid hackId, SubmissionStatus status)
    {
        if (_currentUserId.Value is not { } uid) { return; }
        var myTeam = _teamMembers.Value.FirstOrDefault(m => m.UserId == uid);

        var sub = new Submission
        {
            Id = _editingSubId.Value ?? Guid.NewGuid(),
            HackathonId = hackId,
            TeamId = myTeam?.TeamId,
            UserId = uid,
            Title = _subTitle.Value,
            DescriptionMd = _subDesc.Value,
            Links = _subLinks.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
            Status = status,
            SubmittedAt = status == SubmissionStatus.Submitted ? DateTimeOffset.UtcNow : null
        };

        await SaveSubmissionAsync(sub);
        _subTitle.Value = "";
        _subDesc.Value = "";
        _subLinks.Value = "";
        _editingSubId.Value = null;
        SetStatus($"Submission {(status == SubmissionStatus.Draft ? "saved" : "submitted")}");
    }
}
