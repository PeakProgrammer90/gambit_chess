"""One point of the king's crown. Unity puts three of them on the rim of the king's head, one for each strike."""
from carving import WOOD, Carving
from shapes import group


def crown_point():
    root = group("CrownPoint")
    s = Carving(.1)
    # Broad and blunt: thin points look like ears from across the table.
    s.lathe([(-.05, .066), (.02, .064), (.10, .030), (.135, .012)], WOOD, seg=8)
    s.finish("CrownPoint_Body", parent=root, rough=.0)
    return root


CROWN = [crown_point]
