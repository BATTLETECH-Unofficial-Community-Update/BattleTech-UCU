# Turns README.md into the website's home page (docs/index.md): perl readme-to-home.pl README.md > docs/index.md
# The banner goes, because the site header has it. Links into docs/ become site links; other repository links go to GitHub.
use strict;
use warnings;

while (<>) {
    next if m{\]\(docs/banner\.jpg\)};
    s{\]\((?!https?:|mailto:|#|docs/)}{](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/blob/main/}g;
    s{\]\(docs/}{](}g;
    print;
}
