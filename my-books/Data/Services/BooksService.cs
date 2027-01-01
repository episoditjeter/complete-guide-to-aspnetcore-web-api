using Microsoft.EntityFrameworkCore;
using my_books.Data.Models;
using my_books.Data.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace my_books.Data.Services
{
    public class BooksService
    {
        private AppDbContext _context;
        public BooksService(AppDbContext context)
        {
            _context = context;
        }


        public void AddBookWithAuthors(BookVM book)
        {
            var _book = new Book()
            {
                Title = book.Title,
                Description = book.Description,
                IsRead = book.IsRead,
                DateRead = book.IsRead ? book.DateRead.Value : null,
                Rate = book.IsRead ? book.Rate.Value : null,
                Genre = book.Genre,
                CoverUrl = book.CoverUrl,
                DateAdded = DateTime.Now,
                PublisherId = book.PublisherId
            };
            _context.Books.Add(_book);
            _context.SaveChanges();

            foreach (var id in book.AuthorIds)
            {
                var _book_author = new Book_Author()
                {
                    BookId = _book.Id,
                    AuthorId = id
                };
                _context.Books_Authors.Add(_book_author);
                _context.SaveChanges();
            }
        }
    
        public List<Book> GetAllBooks() => _context.Books.ToList();
        public BookWithAuthorsVM GetBookById(int bookId) 
        {
            var _bookWithAuthors = _context.Books.Where(n => n.Id == bookId).Select(book => new BookWithAuthorsVM()
            {
                Title = book.Title,
                Description = book.Description,
                IsRead = book.IsRead,
                DateRead = book.IsRead ? book.DateRead.Value : null,
                Rate = book.IsRead ? book.Rate.Value : null,
                Genre = book.Genre,
                CoverUrl = book.CoverUrl,
                PublisherName = book.Publisher.Name,
                AuthorNames = book.Book_Authors.Select(n => n.Author.FullName).ToList()
            }).FirstOrDefault();

            return _bookWithAuthors;
        }

        public Book UpdateBookById(int bookId, BookVM book)
        {
            var _book = _context.Books.FirstOrDefault(n => n.Id == bookId);
            if(_book != null)
            {
                _book.Title = book.Title;
                _book.Description = book.Description;
                _book.IsRead = book.IsRead;
                _book.DateRead = book.IsRead ? book.DateRead.Value : null;
                _book.Rate = book.IsRead ? book.Rate.Value : null;
                _book.Genre = book.Genre;
                _book.CoverUrl = book.CoverUrl;

                _context.SaveChanges();
            }

            return _book;
        }

        public void DeleteBookById(int bookId)
        {
            var _book = _context.Books.FirstOrDefault(n => n.Id == bookId);
            if(_book != null)
            {
                _context.Books.Remove(_book);
                _context.SaveChanges();
            }
        }

        public List<BookRecommendationVM> GetRecommendations(int count)
        {
            var allBooks = _context.Books
                .Include(b => b.Book_Authors).ThenInclude(ba => ba.Author)
                .ToList();

            // 1. Books you liked = books you read and rated 4 or 5
            var likedBooks = allBooks.Where(b => b.IsRead && b.Rate >= 4).ToList();

            // 2. What you liked about them: the authors and the genres
            var favoriteAuthors = likedBooks
                .SelectMany(b => b.Book_Authors.Select(ba => ba.Author.FullName))
                .Distinct()
                .ToList();
            var favoriteGenres = likedBooks
                .Where(b => !string.IsNullOrEmpty(b.Genre))
                .Select(b => b.Genre.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            // 3. Look at every unread book and check if it matches
            var matches = new List<(BookRecommendationVM Recommendation, int Points, DateTime DateAdded)>();
            foreach (var book in allBooks.Where(b => !b.IsRead))
            {
                var authorNames = book.Book_Authors.Select(ba => ba.Author.FullName).ToList();
                var favoriteAuthor = authorNames.FirstOrDefault(name => favoriteAuthors.Contains(name));
                var isFavoriteGenre = !string.IsNullOrEmpty(book.Genre)
                    && favoriteGenres.Contains(book.Genre.Trim(), StringComparer.OrdinalIgnoreCase);

                if (favoriteAuthor == null && !isFavoriteGenre)
                {
                    continue; // nothing in common with what you liked
                }

                string reason;
                if (favoriteAuthor != null && isFavoriteGenre)
                    reason = $"You liked other books by {favoriteAuthor} and you like {book.Genre.Trim()} books";
                else if (favoriteAuthor != null)
                    reason = $"You liked other books by {favoriteAuthor}";
                else
                    reason = $"You like {book.Genre.Trim()} books";

                // Same author counts more than same genre
                int points = (favoriteAuthor != null ? 2 : 0) + (isFavoriteGenre ? 1 : 0);

                var recommendation = new BookRecommendationVM()
                {
                    BookId = book.Id,
                    Title = book.Title,
                    Genre = book.Genre,
                    AuthorNames = authorNames,
                    Reason = reason
                };
                matches.Add((recommendation, points, book.DateAdded));
            }

            // 4. Best matches first, newest books first when it is a tie
            return matches
                .OrderByDescending(m => m.Points)
                .ThenByDescending(m => m.DateAdded)
                .Take(count)
                .Select(m => m.Recommendation)
                .ToList();
        }
    }
}
