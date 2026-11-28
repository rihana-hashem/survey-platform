"""Business concepts of comment classification. Depends on nothing outside the standard library."""

from comment_analysis.domain.category import Category, Taxonomy
from comment_analysis.domain.classification_result import ClassificationResult
from comment_analysis.domain.comment_label import CommentLabel
from comment_analysis.domain.sentiment import Sentiment

__all__ = [
    "Category",
    "ClassificationResult",
    "CommentLabel",
    "Sentiment",
    "Taxonomy",
]
