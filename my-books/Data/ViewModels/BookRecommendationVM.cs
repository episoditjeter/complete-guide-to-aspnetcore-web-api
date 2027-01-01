using System.Collections.Generic;

namespace my_books.Data.ViewModels
{
    public class BookRecommendationVM
    {
        public int BookId { get; set; }
        public string Title { get; set; }
        public string Genre { get; set; }
        public List<string> AuthorNames { get; set; }
        public string Reason { get; set; }
    }
}
