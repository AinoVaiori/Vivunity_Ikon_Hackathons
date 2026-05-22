public partial class VivunityApp
{
    private void RenderHackathonListPage(UIView view)
    {
        view.Column(["flex-1 p-6 max-w-[1000px] mx-auto gap-6 w-full"], content: view =>
        {
            view.Row(["items-center justify-between"], content: view =>
            {
                view.Text(["text-2xl font-bold"], "Hackathons");
                if (IsOrganiser)
                {
                    view.Button([Button.PrimaryMd], "+ Create hackathon",
                        onClick: async () => { await CreateHackathonAsync(); NavigateTo(VivPage.Organiser); });
                }
            });

            var hacks = _hackathons.Value.Values.Where(h => h.IsActive).ToList();
            if (hacks.Count == 0)
            {
                view.Box(["py-12 text-center text-sm text-[--text-tertiary]"], content: v =>
                    v.Text(text: "No hackathons yet"));
                return;
            }

            view.Box(["grid grid-cols-1 md:grid-cols-2 gap-4"], content: view =>
            {
                foreach (var hack in hacks)
                {
                    RenderHackathonCard(view, hack);
                }
            });
        });
    }

    private void RenderHackathonCard(UIView view, Hackathon hack)
    {
        var participantCount = _participantApps.Value.Count(a => a.HackathonId == hack.Id);
        var teamCount = _teams.Value.Values.Count(t => t.HackathonId == hack.Id);

        view.Box(["bg-[--bg-card] border border-[--border-secondary] rounded-xl p-5 cursor-pointer hover:border-[--border-brand-secondary] transition-colors"],
            onClick: async () =>
            {
                _activeHackathonId.Value = hack.Id;
                NavigateTo(VivPage.HackathonDetail);
            },
            content: view =>
            {
                view.Column(["gap-3"], content: view =>
                {
                    view.Text(["text-lg font-bold"], hack.Name);
                    if (!string.IsNullOrEmpty(hack.TagLine))
                    {
                        view.Text(["text-sm text-[--text-tertiary]"], hack.TagLine);
                    }
                    view.Text(["text-xs text-[--text-tertiary]"],
                        $"{hack.StartDate:MMM dd} \u2014 {hack.EndDate:MMM dd, yyyy}");
                    view.Row(["gap-4 pt-2 border-t border-[--border-tertiary]"], content: view =>
                    {
                        view.Text(["text-xs text-[--text-tertiary]"], $"{participantCount} participants");
                        view.Text(["text-xs text-[--text-tertiary]"], $"{teamCount} teams");
                        view.Box(["ml-auto px-2 py-0.5 rounded text-xs bg-[--bg-brand-secondary] text-[--text-brand-primary]"],
                            content: v => v.Text(text: hack.Status));
                    });
                });
            });
    }

    private void RenderHackathonDetailPage(UIView view)
    {
        if (_activeHackathonId.Value is not { } hackId || !_hackathons.Value.TryGetValue(hackId, out var hack))
        {
            view.Column(["flex-1 p-6"], content: view =>
            {
                view.Text(["text-sm text-[--text-tertiary]"], "Hackathon not found");
                view.Button([Button.OutlineMd, "mt-3 w-fit"], "\u2190 Back",
                    onClick: async () => { NavigateTo(VivPage.Hackathons); });
            });
            return;
        }

        view.Column(["flex-1 p-6 max-w-[800px] mx-auto gap-6 w-full"], content: view =>
        {
            view.Button(["text-xs text-[--text-tertiary] w-fit"], "\u2190 All hackathons",
                onClick: async () => { NavigateTo(VivPage.Hackathons); });

            view.Column(["bg-[--bg-card] border border-[--border-secondary] rounded-xl p-6 gap-3"], content: view =>
            {
                view.Text(["text-3xl font-bold"], hack.Name);
                if (!string.IsNullOrEmpty(hack.TagLine))
                {
                    view.Text(["text-base text-[--text-tertiary] italic"], hack.TagLine);
                }
                view.Row(["gap-4 text-xs text-[--text-tertiary] pt-2 border-t border-[--border-tertiary] mt-2"], content: view =>
                {
                    view.Text(["text-xs text-[--text-tertiary]"], $"\ud83d\udcc5 {hack.StartDate:MMM dd} \u2014 {hack.EndDate:MMM dd, yyyy}");
                    view.Text(["text-xs text-[--text-tertiary]"], $"\ud83d\udccd {hack.Location}");
                    view.Text(["text-xs text-[--text-tertiary]"], $"\ud83d\udc65 Teams of {hack.MinTeamSize}\u2013{hack.MaxTeamSize}");
                });

                var hasApplied = _currentUserId.Value is { } uid && _participantApps.Value.Any(a => a.UserId == uid && a.HackathonId == hack.Id);
                if (hasApplied)
                {
                    view.Box(["px-4 py-2 rounded-lg bg-[--bg-success-secondary] text-[--text-success-primary] text-sm font-medium w-fit mt-2"],
                        content: v => v.Text(text: "\u2713 Applied"));
                }
                else
                {
                    view.Button([Button.PrimaryMd, "w-fit mt-2"], "Apply as participant",
                        onClick: async () =>
                        {
                            if (_currentUserId.Value is { } cu)
                            {
                                await SaveParticipantAppAsync(new ParticipantApplication
                                {
                                    UserId = cu,
                                    HackathonId = hack.Id
                                });
                                SetStatus("Applied!");
                            }
                        });
                }
            });

            if (!string.IsNullOrEmpty(hack.Content.DescriptionMd))
            {
                view.Column(["bg-[--bg-card] border border-[--border-secondary] rounded-xl p-6 gap-2"], content: view =>
                {
                    view.Text(["text-sm font-semibold"], "About");
                    view.Text(["text-sm text-[--text-secondary] leading-relaxed whitespace-pre-wrap"], hack.Content.DescriptionMd);
                });
            }

            if (hack.Content.Schedule.Count > 0)
            {
                view.Column(["bg-[--bg-card] border border-[--border-secondary] rounded-xl p-6 gap-2"], content: view =>
                {
                    view.Text(["text-sm font-semibold"], "Schedule");
                    foreach (var entry in hack.Content.Schedule)
                    {
                        view.Row(["items-start gap-3 py-2 border-b border-[--border-tertiary] last:border-0"], content: v =>
                        {
                            v.Text(["text-xs font-mono text-[--text-brand-secondary] w-28 shrink-0"], entry.Time);
                            v.Column(["gap-0.5 flex-1"], content: c =>
                            {
                                c.Text(["text-sm font-medium"], entry.Title);
                                if (!string.IsNullOrEmpty(entry.Description))
                                {
                                    c.Text(["text-xs text-[--text-tertiary]"], entry.Description);
                                }
                            });
                        });
                    }
                });
            }

            if (hack.Content.Tracks.Count > 0)
            {
                view.Column(["bg-[--bg-card] border border-[--border-secondary] rounded-xl p-6 gap-3"], content: view =>
                {
                    view.Text(["text-sm font-semibold"], "Tracks");
                    foreach (var t in hack.Content.Tracks)
                    {
                        view.Column(["gap-1 py-2 border-b border-[--border-tertiary] last:border-0"], content: v =>
                        {
                            v.Text(["text-sm font-medium"], t.Name);
                            if (!string.IsNullOrEmpty(t.Description))
                            {
                                v.Text(["text-xs text-[--text-tertiary]"], t.Description);
                            }
                        });
                    }
                });
            }
        });
    }
}
