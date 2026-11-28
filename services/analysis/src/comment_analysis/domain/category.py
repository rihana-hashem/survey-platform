"""Guest-experience categories and the versioned taxonomy that groups them."""

import re
from collections import Counter
from collections.abc import Iterable
from dataclasses import dataclass

_CODE_PATTERN = re.compile(r"[A-Z][A-Z0-9]*(?:_[A-Z0-9]+)*")


@dataclass(frozen=True, slots=True)
class Category:
    """One category that a comment can be classified into.

    ``code`` is the stable identifier stored with every label, so it must never change once
    labels exist. ``name`` and ``description`` may be reworded, which changes the prompt.
    """

    code: str
    name: str
    description: str

    def __post_init__(self) -> None:
        if _CODE_PATTERN.fullmatch(self.code) is None:
            raise ValueError(f"Category code must be UPPER_SNAKE_CASE, got {self.code!r}.")
        if not self.name.strip():
            raise ValueError(f"Category {self.code} must have a name.")
        if not self.description.strip():
            raise ValueError(f"Category {self.code} must have a description.")


@dataclass(frozen=True, slots=True)
class Taxonomy:
    """An ordered, numbered set of categories.

    The order is preserved because it determines the order shown to the model.
    """

    version: int
    categories: tuple[Category, ...]

    def __post_init__(self) -> None:
        object.__setattr__(self, "categories", tuple(self.categories))
        if self.version < 1:
            raise ValueError(f"Taxonomy version must be positive, got {self.version}.")
        if not self.categories:
            raise ValueError("A taxonomy needs at least one category.")
        _reject_duplicates((c.code for c in self.categories), "code")
        _reject_duplicates((c.name.casefold() for c in self.categories), "name")

    @property
    def codes(self) -> tuple[str, ...]:
        return tuple(category.code for category in self.categories)

    def __contains__(self, code: object) -> bool:
        return isinstance(code, str) and code in self.codes

    def __getitem__(self, code: str) -> Category:
        for category in self.categories:
            if category.code == code:
                return category
        raise KeyError(code)


def _reject_duplicates(values: Iterable[str], what: str) -> None:
    duplicates = sorted(value for value, count in Counter(values).items() if count > 1)
    if duplicates:
        raise ValueError(f"Taxonomy has duplicate category {what}s: {', '.join(duplicates)}.")
