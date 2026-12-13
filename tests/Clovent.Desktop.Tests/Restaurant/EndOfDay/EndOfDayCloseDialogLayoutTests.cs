using Clovent.Desktop.Restaurant.EndOfDay;
using Clovent.Desktop.Sessions;
using Clovent.Restaurant.Application.DayClose.Dtos;
using Clovent.Restaurant.Application.DayClose.Queries;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clovent.Desktop.Tests.Restaurant.EndOfDay;

[Collection(nameof(WinFormsDesignTime))]
public sealed class EndOfDayCloseDialogLayoutTests
{
    [Theory]
    [InlineData(690)]
    [InlineData(360)]
    public void SummaryAndNotesHaveSpaceAndFooterStaysVisible(int height)
    {
        using var services = new ServiceCollection()
            .AddTransient<IRequestHandler<GetBusinessDaySummaryQuery, BusinessDaySummaryDto>, SummaryHandler>()
            .BuildServiceProvider();
        using var dialog = new EndOfDayCloseDialog(new Mediator(services), new CurrentSession(),
            Guid.NewGuid(), "Metropolitan Branch", new DateOnly(2026, 10, 10));

        dialog.ClientSize = new Size(820, height);
        dialog.Show();
        dialog.PerformLayout();

        var chrome = Assert.IsType<TableLayoutPanel>(Assert.Single(dialog.Controls.Cast<Control>()));
        var scrollHost = Assert.IsType<Panel>(chrome.GetControlFromPosition(0, 0));
        var footer = Assert.IsType<FlowLayoutPanel>(chrome.GetControlFromPosition(0, 1));
        var content = Assert.IsType<TableLayoutPanel>(Assert.Single(scrollHost.Controls.Cast<Control>()));
        var cards = Assert.IsType<TableLayoutPanel>(content.GetControlFromPosition(0, 2));
        var grid = Assert.IsType<GridControl>(content.GetControlFromPosition(0, 3));
        var notesPanel = Assert.IsType<Panel>(content.GetControlFromPosition(0, 4));
        var notes = Assert.Single(notesPanel.Controls.OfType<MemoEdit>());
        var view = Assert.IsType<GridView>(grid.MainView);

        Assert.Equal(9, cards.Controls.Count);
        foreach (PanelControl card in cards.Controls)
        {
            var labels = card.Controls.OfType<LabelControl>().OrderBy(label => label.Top).ToArray();
            Assert.Equal(2, labels.Length);
            Assert.True(labels[0].Bottom <= labels[1].Top);
            Assert.True(card.ClientRectangle.Contains(labels[1].Bounds), $"Value {labels[1].Bounds} clips in {card.ClientRectangle}.");
            Assert.NotEqual("-", labels[1].Text);
        }

        Assert.True(grid.Height > view.ColumnPanelRowHeight + view.RowHeight);
        Assert.False(view.OptionsView.ColumnAutoWidth);
        Assert.True(view.Columns["CashierName"].Width > 80);
        Assert.True(notes.Height > 20);
        Assert.True(scrollHost.Bottom <= footer.Top);
        Assert.True(chrome.ClientRectangle.Contains(footer.Bounds));
        Assert.All(footer.Controls.OfType<SimpleButton>(), button =>
            Assert.True(footer.ClientRectangle.Contains(button.Bounds), $"Button {button.Bounds} clips in {footer.ClientRectangle}."));
        Assert.Equal(height == 360, scrollHost.VerticalScroll.Visible);
    }

    private sealed class SummaryHandler : IRequestHandler<GetBusinessDaySummaryQuery, BusinessDaySummaryDto>
    {
        public Task<BusinessDaySummaryDto> Handle(GetBusinessDaySummaryQuery request, CancellationToken cancellationToken)
        {
            var opened = new DateTimeOffset(2026, 10, 10, 8, 0, 0, TimeSpan.Zero);
            var shift = new ShiftDayCloseItemDto(Guid.NewGuid(), 1234, "Test Cashier With A Long Name",
                Guid.NewGuid(), opened, opened.AddHours(8), "Closed", 4000m, 11065.25m, 11065.25m, 0m, null);
            return Task.FromResult(new BusinessDaySummaryDto(request.BranchId, request.BusinessDate, false, null,
                [], [shift], 1, 1, 7065.25m, 7065.25m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, true,
                CustomerCollections: 0m));
        }
    }
}
