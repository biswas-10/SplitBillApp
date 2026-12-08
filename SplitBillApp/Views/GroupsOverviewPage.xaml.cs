using SplitBillApp.Services;
using SplitBillApp.Pages;
using SplitBillApp.ViewModels;

namespace SplitBillApp.Views;

public partial class GroupsOverviewPage : ContentPage
{
    private readonly GroupsOverviewViewModel _viewModel;

    public GroupsOverviewPage(GroupsOverviewViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadGroupsAsync();
    }

    private readonly MinimalCollabAuthService _collabAuth = new();

    private async void RefreshCollabHeaderAndInvites()
    {
        try
        {
            var activeUser = await _collabAuth.GetActiveUsernameAsync();
            if (SessionUserLabel is not null)
            {
                SessionUserLabel.Text = string.IsNullOrWhiteSpace(activeUser)
                    ? "Session: Local / Guest"
                    : $"Signed in as @{activeUser}";
            }

            if (string.IsNullOrWhiteSpace(activeUser) || IncomingInvitesSection is null || OverviewInvitesList is null)
                return;

            var summary = await _collabAuth.GetInvitesAndFriendsAsync();
            OverviewInvitesList.Children.Clear();

            if (summary.Incoming.Count == 0)
            {
                IncomingInvitesSection.IsVisible = false;
                return;
            }

            IncomingInvitesSection.IsVisible = true;
            foreach (var invite in summary.Incoming)
            {
                var row = new HorizontalStackLayout { Spacing = 8 };
                row.Children.Add(new Label
                {
                    Text = $"Invite from @{invite.FromUsername}",
                    VerticalOptions = LayoutOptions.Center,
                    });

                var acceptBtn = new Button { Text = "Accept", Padding = new Thickness(10, 4) };
                acceptBtn.Clicked += async (_, _) =>
                {
                    await _collabAuth.RespondToInviteAsync(invite.Id, true);
                    RefreshCollabHeaderAndInvites();
                };

                var declineBtn = new Button { Text = "Decline", Padding = new Thickness(10, 4) };
                declineBtn.Clicked += async (_, _) =>
                {
                    await _collabAuth.RespondToInviteAsync(invite.Id, false);
                    RefreshCollabHeaderAndInvites();
                };

                row.Children.Add(acceptBtn);
                row.Children.Add(declineBtn);
                OverviewInvitesList.Children.Add(row);
            }
        }
        catch
        {
            // Keep overview resilient when offline or API is stopped
        }
    }

    private async void OnOpenAccountClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new MinimalCollabPage());
    }

    private async void OnQuickLogoutClicked(object? sender, EventArgs e)
    {
        await _collabAuth.LogoutAsync();
        if (Application.Current is not null)
        {
            Application.Current.Windows[0].Page = new NavigationPage(new MinimalCollabPage());
        }
    }
}


