using System;
using System.Collections.Generic;
using System.Text;

using stud_helper_bot.Api.Models;
using stud_helper_bot.Api.Services;
using stud_helper_bot.Api.Storage;
using Xunit;

namespace stud_helper_bot.Tests;

public class QuestionServiceTests
{
    [Fact]
    public void Create_ValidRequest_AddsQuestionAndIncrementsCount()
    {
        var store = new BotMemoryStore();
        var initialCount = store.Questions.Count;
        var service = new QuestionService(store);

        var result = service.Create(new CreateQuestionRequest(100200300, "Коли починається поселення в гуртожиток?"));

        Assert.True(result.Success);
        Assert.Equal(201, result.StatusCode);
        Assert.NotNull(result.Data);
        Assert.Equal(initialCount + 1, store.Questions.Count);
        Assert.Equal("Коли починається поселення в гуртожиток?", store.Questions[^1].Text);
        Assert.Equal(100200300, store.Questions[^1].StudentTelegramId);
    }

    [Fact]
    public void Create_ShortText_Returns400AndLeavesStoreUnchanged()
    {
        var store = new BotMemoryStore();
        var initialCount = store.Questions.Count;
        var service = new QuestionService(store);

        var result = service.Create(new CreateQuestionRequest(100200300, "Прив"));

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
        Assert.Equal("invalid_question_text", result.Error?.Code);
        Assert.Equal(initialCount, store.Questions.Count);
        Assert.Empty(store.Questions);
    }

    [Fact]
    public void Create_DuplicateQuestionFromSameStudent_Returns409AndLeavesStoreUnchanged()
    {
        var store = new BotMemoryStore();
        var service = new QuestionService(store);
        var request = new CreateQuestionRequest(100200300, "Де знайти реквізити для оплати?");

        var first = service.Create(request);
        var countAfterFirst = store.Questions.Count;
        var snapshotAfterFirst = store.Questions.Select(q => (q.Id, q.StudentTelegramId, q.Text)).ToList();

        var duplicate = service.Create(request);

        Assert.True(first.Success);
        Assert.Equal(1, countAfterFirst);
        Assert.False(duplicate.Success);
        Assert.Equal(409, duplicate.StatusCode);
        Assert.Equal("duplicate_question", duplicate.Error?.Code);
        Assert.Equal(countAfterFirst, store.Questions.Count);
        var actualAfterDuplicate = store.Questions.Select(q => (q.Id, q.StudentTelegramId, q.Text)).ToList();
        Assert.Equal(snapshotAfterFirst, actualAfterDuplicate);
    }

    [Fact]
    public void GetByStudentTelegramId_InvalidId_Returns400()
    {
        var store = new BotMemoryStore();
        var service = new QuestionService(store);

        var result = service.GetByStudentTelegramId(0);

        Assert.False(result.Success);
        Assert.Equal(400, result.StatusCode);
        Assert.Null(result.Items);
        Assert.Equal("invalid_student_id", result.Error?.Code);
    }

    [Fact]
    public void GetByStudentTelegramId_NoQuestionsForStudent_Returns200WithEmptyList()
    {
        var store = new BotMemoryStore();
        var service = new QuestionService(store);

        var result = service.GetByStudentTelegramId(999888777);

        Assert.True(result.Success);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(result.Items);
        Assert.Empty(result.Items);
    }

    [Fact]
    public void GetByStudentTelegramId_ExistingQuestions_ReturnsOnlyMatchingStudentQuestions()
    {
        var store = new BotMemoryStore();
        var service = new QuestionService(store);

        service.Create(new CreateQuestionRequest(100200300, "Коли починається поселення в гуртожиток?"));
        service.Create(new CreateQuestionRequest(555666777, "Де знайти реквізити для оплати?"));
        service.Create(new CreateQuestionRequest(100200300, "Чи потрібен студентський квиток для входу?"));

        var result = service.GetByStudentTelegramId(100200300);

        Assert.True(result.Success);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(result.Items);
        Assert.Equal(2, result.Items.Count);
        Assert.All(result.Items, q => Assert.Equal(100200300, q.StudentTelegramId));
    }
}