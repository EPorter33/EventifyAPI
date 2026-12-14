using EventifyAPI.Controllers;
using EventifyAPI.Data;
using EventifyAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventifyAPI.Tests;

public class EventsControllerTests
{
    [Fact]
    public async Task CreateEvent_PersistsEventAndReturnsCreated()
    {
        await using var context = CreateContext();
        var controller = new EventsController(context);
        var eventItem = CreateEventItem();

        var result = await controller.CreateEvent(eventItem);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(EventsController.GetEvent), created.ActionName);
        Assert.Equal(eventItem, created.Value);
        Assert.Equal(1, await context.Events.CountAsync());
    }

    [Fact]
    public async Task GetEvents_ReturnsAllAvailableEvents()
    {
        await using var context = CreateContext();
        context.Events.AddRange(CreateEventItem("One"), CreateEventItem("Two"));
        await context.SaveChangesAsync();
        var controller = new EventsController(context);

        var result = await controller.GetEvents();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var events = Assert.IsAssignableFrom<IEnumerable<EventItem>>(ok.Value);
        Assert.Equal(2, events.Count());
    }

    [Fact]
    public async Task GetEvent_WhenEventExistsReturnsOk()
    {
        await using var context = CreateContext();
        var eventItem = CreateEventItem();
        context.Events.Add(eventItem);
        await context.SaveChangesAsync();
        var controller = new EventsController(context);

        var result = await controller.GetEvent(eventItem.Id);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(eventItem.Id, Assert.IsType<EventItem>(ok.Value).Id);
    }

    [Fact]
    public async Task GetEvent_WhenEventDoesNotExistReturnsNotFound()
    {
        await using var context = CreateContext();
        var controller = new EventsController(context);

        var result = await controller.GetEvent(999);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task UpdateEvent_PersistsUpdatedInformationAndReturnsOk()
    {
        await using var context = CreateContext();
        var eventItem = CreateEventItem();
        context.Events.Add(eventItem);
        await context.SaveChangesAsync();
        var controller = new EventsController(context);
        var updated = new EventItem
        {
            Id = eventItem.Id,
            Title = "Updated title",
            Date = "2026-12-20",
            Location = "Updated venue",
            Description = "Updated description"
        };

        var result = await controller.UpdateEvent(eventItem.Id, updated);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var returnedEvent = Assert.IsType<EventItem>(ok.Value);
        Assert.Equal("Updated title", returnedEvent.Title);
        Assert.Equal("Updated venue", returnedEvent.Location);

        var savedEvent = await context.Events.FindAsync(eventItem.Id);
        Assert.NotNull(savedEvent);
        Assert.Equal("Updated title", savedEvent.Title);
        Assert.Equal("Updated description", savedEvent.Description);
    }

    [Fact]
    public async Task UpdateEvent_WhenIdsDoNotMatchReturnsBadRequest()
    {
        await using var context = CreateContext();
        var controller = new EventsController(context);

        var result = await controller.UpdateEvent(1, CreateEventItem());

        Assert.IsType<BadRequestResult>(result.Result);
    }

    [Fact]
    public async Task UpdateEvent_WhenEventDoesNotExistReturnsNotFound()
    {
        await using var context = CreateContext();
        var controller = new EventsController(context);
        var eventItem = CreateEventItem();
        eventItem.Id = 999;

        var result = await controller.UpdateEvent(999, eventItem);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task DeleteEvent_WhenEventExistsRemovesItAndReturnsNoContent()
    {
        await using var context = CreateContext();
        var eventItem = CreateEventItem();
        context.Events.Add(eventItem);
        await context.SaveChangesAsync();
        var controller = new EventsController(context);

        var result = await controller.DeleteEvent(eventItem.Id);

        Assert.IsType<NoContentResult>(result);
        Assert.Null(await context.Events.FindAsync(eventItem.Id));
    }

    [Fact]
    public async Task DeleteEvent_WhenEventDoesNotExistReturnsNotFound()
    {
        await using var context = CreateContext();
        var controller = new EventsController(context);

        var result = await controller.DeleteEvent(999);

        Assert.IsType<NotFoundResult>(result);
    }

    private static EventifyDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<EventifyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new EventifyDbContext(options);
    }

    private static EventItem CreateEventItem(string title = "Community Meetup")
    {
        return new EventItem
        {
            Title = title,
            Date = "2026-12-18",
            Location = "City Hall",
            Description = "A community event"
        };
    }
}
