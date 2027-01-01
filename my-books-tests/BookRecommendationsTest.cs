using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using my_books.Controllers;
using my_books.Data;
using my_books.Data.Models;
using my_books.Data.Services;
using NUnit.Framework;
using System;
using System.Linq;

namespace my_books_tests
{
    public class BookRecommendationsTest
    {
        private static DbContextOptions<AppDbContext> dbContextOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: "BookRecommendationsDbTest")
            .Options;

        AppDbContext context;
        BooksService booksService;

        [OneTimeSetUp]
        public void Setup()
        {
            context = new AppDbContext(dbContextOptions);
            context.Database.EnsureCreated();

            SeedDatabase();

            booksService = new BooksService(context);
        }

        [Test, Order(1)]
        public void GetRecommendations_LikedCrimeAndPunishment_RecommendsClassicsWithTheIdiotFirst_Test()
        {
            var result = booksService.GetRecommendations(5);

            TestContext.Progress.WriteLine("");
            TestContext.Progress.WriteLine("Liked:     Crime and Punishment (5/5)");
            TestContext.Progress.WriteLine("Disliked:  The Hobbit (1/5)");
            TestContext.Progress.WriteLine("Recommended:");
            foreach (var book in result)
            {
                TestContext.Progress.WriteLine($"   {book.Title} - {book.Reason}");
            }
            TestContext.Progress.WriteLine("");

            Assert.That(result.Select(b => b.Title), Is.EqualTo(new[] { "The Idiot", "The Plague", "Moby Dick", "For Whom the Bell Tolls" }));
            Assert.That(result[0].Reason, Is.EqualTo("You liked other books by Fyodor Dostoyevsky and you like Classic books"));
            Assert.That(result[1].Reason, Is.EqualTo("You like Classic books"));
        }

        [Test, Order(2)]
        public void GetRecommendations_DoesNotRecommendReadOrDislikedBooks_Test()
        {
            var titles = booksService.GetRecommendations(5).Select(b => b.Title).ToList();

            Assert.That(titles, Has.None.EqualTo("Crime and Punishment")); // already read
            Assert.That(titles, Has.None.EqualTo("The Two Towers"));       // Tolkien + Fantasy, but The Hobbit got 1/5
            Assert.That(titles, Has.None.EqualTo("Tartuffe"));             // nothing in common
        }

        [Test, Order(3)]
        public void GetRecommendations_WithCount_ReturnsOnlyThatMany_Test()
        {
            var result = booksService.GetRecommendations(1);

            Assert.That(result.Count, Is.EqualTo(1));
            Assert.That(result[0].Title, Is.EqualTo("The Idiot"));
        }

        [Test, Order(4)]
        public void HTTPGET_GetRecommendations_WithInvalidCount_ReturnsBadRequest_Test()
        {
            var booksController = new BooksController(booksService);

            IActionResult actionResult = booksController.GetRecommendations(0);

            Assert.That(actionResult, Is.TypeOf<BadRequestObjectResult>());
        }

        [OneTimeTearDown]
        public void CleanUp()
        {
            context.Database.EnsureDeleted();
        }

        private void SeedDatabase()
        {
            context.Publishers.Add(new Publisher() { Id = 1, Name = "Classics House" });

            context.Authors.AddRange(
                new Author() { Id = 1, FullName = "Molière" },
                new Author() { Id = 2, FullName = "Fyodor Dostoyevsky" },
                new Author() { Id = 3, FullName = "Albert Camus" },
                new Author() { Id = 4, FullName = "Herman Melville" },
                new Author() { Id = 5, FullName = "Evgjeni Harizi" },
                new Author() { Id = 6, FullName = "J.R.R. Tolkien" },
                new Author() { Id = 7, FullName = "Ernest Hemingway" });

            var today = new DateTime(2027, 1, 1);
            context.Books.AddRange(
                new Book() { Id = 1, Title = "Tartuffe", Genre = "Comedy", IsRead = false, DateAdded = today.AddDays(-1), PublisherId = 1 },
                new Book() { Id = 2, Title = "The Idiot", Genre = "Classic", IsRead = false, DateAdded = today.AddDays(-2), PublisherId = 1 },
                new Book() { Id = 3, Title = "Crime and Punishment", Genre = "Classic", IsRead = true, Rate = 5, DateRead = today, DateAdded = today.AddDays(-3), PublisherId = 1 },
                new Book() { Id = 4, Title = "The Plague", Genre = "Classic", IsRead = false, DateAdded = today.AddDays(-4), PublisherId = 1 },
                new Book() { Id = 5, Title = "Moby Dick", Genre = "Classic", IsRead = false, DateAdded = today.AddDays(-5), PublisherId = 1 },
                new Book() { Id = 6, Title = "Si te gatuajm", Genre = "Cooking", IsRead = false, DateAdded = today.AddDays(-6), PublisherId = 1 },
                new Book() { Id = 7, Title = "The Hobbit", Genre = "Fantasy", IsRead = true, Rate = 1, DateRead = today, DateAdded = today.AddDays(-7), PublisherId = 1 },
                new Book() { Id = 8, Title = "The Two Towers", Genre = "Fantasy", IsRead = false, DateAdded = today.AddDays(-8), PublisherId = 1 },
                new Book() { Id = 9, Title = "For Whom the Bell Tolls", Genre = "Classic", IsRead = false, DateAdded = today.AddDays(-9), PublisherId = 1 });

            context.Books_Authors.AddRange(
                new Book_Author() { Id = 1, BookId = 1, AuthorId = 1 },
                new Book_Author() { Id = 2, BookId = 2, AuthorId = 2 },
                new Book_Author() { Id = 3, BookId = 3, AuthorId = 2 },
                new Book_Author() { Id = 4, BookId = 4, AuthorId = 3 },
                new Book_Author() { Id = 5, BookId = 5, AuthorId = 4 },
                new Book_Author() { Id = 6, BookId = 6, AuthorId = 5 },
                new Book_Author() { Id = 7, BookId = 7, AuthorId = 6 },
                new Book_Author() { Id = 8, BookId = 8, AuthorId = 6 },
                new Book_Author() { Id = 9, BookId = 9, AuthorId = 7 });

            context.SaveChanges();
        }
    }
}
