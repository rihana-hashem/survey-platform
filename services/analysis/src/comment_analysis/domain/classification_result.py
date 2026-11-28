"""The outcome of classifying one comment."""

from dataclasses import dataclass

from comment_analysis.domain.comment_label import CommentLabel


@dataclass(frozen=True, slots=True)
class ClassificationResult:
    """The labels assigned to one comment.

    A comment gets at most one label per category, carrying that category's dominant
    sentiment. An empty result is valid: the comment matched no category (for example "ok").
    """

    labels: tuple[CommentLabel, ...] = ()

    def __post_init__(self) -> None:
        object.__setattr__(self, "labels", tuple(self.labels))
        seen: set[str] = set()
        for label in self.labels:
            if label.category_code in seen:
                raise ValueError(f"Duplicate label for category {label.category_code}.")
            seen.add(label.category_code)

    @property
    def is_empty(self) -> bool:
        return not self.labels

    @property
    def category_codes(self) -> tuple[str, ...]:
        return tuple(label.category_code for label in self.labels)
