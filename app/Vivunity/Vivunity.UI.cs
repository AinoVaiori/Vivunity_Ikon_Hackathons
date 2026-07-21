public partial class VivunityApp
{

    private void RenderPublicHeader(UIView view)
    {
        view.Row([
            "w-full items-center justify-between px-8 py-4",
        "border-b border-[--border-secondary] bg-[--bg-card]"
        ], content: view =>
        {
            view.Text(
                ["text-lg font-bold text-[--text-primary]"],
                "Vivunity"
            );

            view.Row(["items-center gap-5"], content: view =>
            {
                SidebarLink(view, VivPage.Landing, "Home");
                SidebarLink(view, VivPage.Hackathons, "Hackathons");
                SidebarLink(view, VivPage.Vivi, "Talk to Vivi");
            });
        });
    }
    private void RenderSidebar(UIView view)
    {
        view.Column([
            "w-60 min-h-screen bg-[--bg-card] border-r border-[--border-secondary]",
            "py-5 px-3 gap-0.5 shrink-0"
        ], content: view =>
        {
            view.Row(["items-center gap-2.5 px-3 py-2 mb-6"], content: view =>
            {
                view.Box([
                    "w-8 h-8 rounded-lg flex items-center justify-center",
                    "bg-gradient-to-br from-[--brand-500] to-[--brand-700]",
                    "shadow-[0_4px_12px_-4px_rgba(126,86,216,0.5)]"
                ], content: v => v.Icon(["w-4 h-4 text-white"], name: "zap"));

                view.Column(["gap-0"], content: v =>
                {
                    v.Text(["text-base font-bold tracking-tight text-[--text-primary] font-heading"], "Vivunity");
                    v.Text(["text-[10px] text-[--text-quaternary] -mt-0.5"], "AI-native");
                });
            });

            view.Column(["gap-0.5"], content: view =>
            {
                // Public navigation
                SidebarItem(view, VivPage.Landing, "Home", "home");
                SidebarItem(view, VivPage.Hackathons, "Hackathons", "trophy");
                SidebarItem(view, VivPage.Vivi, "Talk to Vivi", "sparkles");

                // Navigation available only to signed-in users
                if (IsAuthenticated)
                {
                    view.Box(["h-3"]);

                    SidebarItem(view, VivPage.Profile, "Profile", "user-round");
                    SidebarItem(view, VivPage.Matches, "Matches", "heart-handshake");
                    SidebarItem(view, VivPage.Messages, "Messages", "message-circle");
                    SidebarItem(view, VivPage.Dashboard, "Dashboard", "layout-dashboard");

                    if (_activeTeamId.Value != null)
                    {
                        SidebarItem(view, VivPage.TeamRoom, "Team Room", "users-round");
                    }
                }
            });

            if (IsOrganiser)
            {
                view.Column(["gap-0.5 mt-6 pt-4 border-t border-[--border-tertiary]"], content: view =>
                {
                    view.Text([
                        "text-[10px] uppercase tracking-[0.1em] text-[--text-quaternary] px-3 mb-2 font-semibold"
                    ], "Organiser");
                    SidebarItem(view, VivPage.Organiser, "Manage", "settings-2");
                    SidebarItem(view, VivPage.Judging, "Judging", "gavel");
                });
            }

            if (IsAdmin)
            {
                view.Column(["gap-0.5 mt-6 pt-4 border-t border-[--border-tertiary]"], content: view =>
                {
                    view.Text([
                        "text-[10px] uppercase tracking-[0.1em] text-[--text-quaternary] px-3 mb-2 font-semibold"
                    ], "Admin");
                    SidebarItem(view, VivPage.Admin, "Admin Panel", "shield");
                });
            }

            view.Box(["flex-1"]);

            view.Row(["gap-2 px-3 mt-2 text-[10px] text-[--text-quaternary]"], content: view =>
            {
                SidebarLink(view, VivPage.Faq, "FAQ");
                view.Text(text: "\u00b7");
                SidebarLink(view, VivPage.Privacy, "Privacy");
                view.Text(text: "\u00b7");
                SidebarLink(view, VivPage.Terms, "Terms");
            });

            view.Box([
                "flex items-center justify-between gap-2 px-3 py-2 mt-2 rounded-lg cursor-pointer",
                "border border-[--border-tertiary] bg-[--bg-secondary] hover:bg-[--bg-tertiary]",
                "transition-colors"
            ], onClick: ToggleThemeAsync, content: view =>
            {
                view.Row(["items-center gap-2"], content: v =>
                {
                    v.Icon(["w-3.5 h-3.5 text-[--text-tertiary]"],
                        name: _currentTheme.Value == Constants.DarkTheme ? "sun" : "moon");
                    v.Text(["text-xs font-medium text-[--text-secondary]"],
                        _currentTheme.Value == Constants.DarkTheme ? "Light mode" : "Dark mode");
                });
            });

            if (CurrentUser is { } user)
            {
                view.Row([
                    "items-center gap-2.5 px-3 py-2 mt-2 rounded-lg",
                    "border border-[--border-tertiary] bg-[--bg-secondary]"
                ], content: view =>
                {
                    view.Box([
                        "w-7 h-7 rounded-full flex items-center justify-center text-xs font-bold text-white shrink-0",
                        "bg-gradient-to-br from-[--brand-400] to-[--brand-600]"
                    ], content: v => v.Text(text: user.DisplayName.Length > 0 ? user.DisplayName[..1].ToUpper() : "?"));
                    view.Column(["gap-0 min-w-0 flex-1"], content: v =>
                    {
                        v.Text(["text-xs font-semibold text-[--text-primary] truncate"], user.DisplayName);
                        v.Text(["text-[10px] text-[--text-quaternary]"], user.Role.ToString());
                    });
                });
            }
        });
    }

    private void SidebarLink(UIView view, VivPage page, string label)
    {
        view.Box(["cursor-pointer hover:text-[--text-secondary] transition-colors"],
            onClick: async () => { NavigateTo(page); },
            content: v => v.Text(text: label));
    }

    private void SidebarItem(UIView view, VivPage page, string label, string icon)
    {
        var active = _page.Value == page;
        var style = active
            ? "flex items-center gap-2.5 px-3 py-2 rounded-lg cursor-pointer " +
              "bg-[--bg-brand-primary] text-[--text-brand-primary] font-semibold text-sm " +
              "shadow-[inset_0_0_0_1px_var(--border-brand-secondary)]"
            : "flex items-center gap-2.5 px-3 py-2 rounded-lg cursor-pointer " +
              "text-[--text-tertiary] hover:bg-[--bg-secondary] hover:text-[--text-primary] text-sm " +
              "transition-colors duration-150";

        view.Box([style], onClick: async () => { NavigateTo(page); }, content: v =>
        {
            v.Icon(["w-4 h-4 shrink-0"], name: icon);
            v.Text(text: label);
        });
    }
}
