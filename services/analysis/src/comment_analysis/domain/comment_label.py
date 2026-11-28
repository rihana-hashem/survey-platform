"""One category assigned to a comment."""

import math
from dataclasses import dataclass

from comment_analysis.domain.sentiment import Sentiment


@dataclass(frozen=True, slots=True)
class CommentLabel:
    """A category assigned to a comment, with the sentiment expressed about it.

    ``confidence`` is the model's self-reported certainty between 0 and 1. It is an ordinal
    signal, not a calibrated probability.
    """

    category_code: str
    sentiment: Sentiment
    confidence: float
    reason: str = ""

    def __post_init__(self) -> None:
        if not self.category_code.strip():
            raise ValueError("A label needs a category code.")
        object.__setattr__(self, "sentiment", Sentiment(self.sentiment))
        if not math.isfinite(self.confidence) or not 0.0 <= self.confidence <= 1.0:
            raise ValueError(f"Confidence must be between 0 and 1, got {self.confidence!r}.")
        object.__setattr__(self, "reason", self.reason.strip())
