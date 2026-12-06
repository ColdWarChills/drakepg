"""Save a YouTube video's captions as a readable transcript, for the /video skill (.claude/skills/video/).

Usage:  python scripts/yt_transcript.py <link> [--lang en] [--out transcripts]
        python scripts/yt_transcript.py            (asks for the link)

Takes any YouTube link: watch?v=, youtu.be/, /shorts/, /live/, /embed/, m./music. hosts, extra ?si= / &t= parts,
or a bare 11-character id. Picks English captions if there are any (written by a person before auto-made), else the
video's own language. Writes transcripts/<date>_<title>_<id>.md (git-ignored: transcripts are other people's words),
with a [mm:ss] stamp every ~30 s so points can be cited and linked (https://youtu.be/<id>?t=<seconds>).
Needs: pip install youtube-transcript-api  (1.2.x API: YouTubeTranscriptApi().list / .fetch).
Exit codes: 0 saved, 1 bad link or other error, 2 the video has no captions, 3 YouTube blocked the request.
"""
import argparse
import datetime
import json
import re
import sys
import textwrap
import urllib.parse
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
ID_RE = re.compile(r'^[A-Za-z0-9_-]{11}$')


def video_id(link: str) -> str | None:
    link = link.strip().strip('<>"\'')
    if ID_RE.match(link):
        return link
    if '://' not in link:
        link = 'https://' + link
    url = urllib.parse.urlparse(link)
    host = (url.hostname or '').lower().removeprefix('www.').removeprefix('m.').removeprefix('music.')
    parts = [p for p in url.path.split('/') if p]
    found = None
    if host == 'youtu.be' and parts:
        found = parts[0]
    elif host in ('youtube.com', 'youtube-nocookie.com'):
        if parts and parts[0] in ('shorts', 'live', 'embed', 'v', 'e') and len(parts) > 1:
            found = parts[1]
        else:
            found = urllib.parse.parse_qs(url.query).get('v', [None])[0]
    return found if found and ID_RE.match(found) else None


def video_info(vid: str) -> dict:
    """Title and channel from YouTube's public oEmbed page (no key); empty if it fails."""
    query = urllib.parse.urlencode({'url': f'https://www.youtube.com/watch?v={vid}', 'format': 'json'})
    try:
        with urllib.request.urlopen(f'https://www.youtube.com/oembed?{query}', timeout=15) as r:
            data = json.load(r)
        return {'title': data.get('title', ''), 'channel': data.get('author_name', '')}
    except Exception:
        return {'title': '', 'channel': ''}


def pick_transcript(transcripts, langs):
    """English (or --lang) written by a person, then auto-made; else the first written one, else the first auto-made."""
    items = list(transcripts)
    for generated in (False, True):
        for lang in langs:
            for t in items:
                if t.is_generated == generated and (t.language_code == lang or t.language_code.startswith(lang + '-')):
                    return t
    for generated in (False, True):
        for t in items:
            if t.is_generated == generated:
                return t
    return None


def stamp(seconds: float) -> str:
    s = int(seconds)
    h, rest = divmod(s, 3600)
    m, sec = divmod(rest, 60)
    return f'{h}:{m:02d}:{sec:02d}' if h else f'{m:02d}:{sec:02d}'


def paragraphs(snippets, every: float = 30.0):
    """Join caption lines into ~30 s paragraphs, each starting with its [mm:ss] stamp."""
    out, start, words = [], None, []
    for s in snippets:
        text = ' '.join(s.text.replace('\n', ' ').split())
        if not text:
            continue
        if start is None:
            start = s.start
        words.append(text)
        if s.start - start >= every and text.rstrip()[-1:] in '.?!' or s.start - start >= every * 1.5:
            out.append((start, ' '.join(words)))
            start, words = None, []
    if words:
        out.append((start, ' '.join(words)))
    return out


def slug(title: str) -> str:
    s = re.sub(r'[^a-z0-9]+', '-', title.lower()).strip('-')
    return s[:50].rstrip('-') or 'video'


def main() -> int:
    try:
        sys.stdout.reconfigure(encoding='utf-8')
    except Exception:
        pass
    p = argparse.ArgumentParser(description='Save a YouTube video transcript.')
    p.add_argument('link', nargs='?', help='YouTube link or video id')
    p.add_argument('--lang', default='en', help='preferred caption languages, comma separated (default en)')
    p.add_argument('--out', default=str(ROOT / 'transcripts'), help='folder for the transcript (default transcripts/)')
    args = p.parse_args()
    link = args.link or input('Paste YouTube link: ')
    vid = video_id(link)
    if not vid:
        print(f'ERROR: not a YouTube link: {link}')
        return 1

    try:
        from youtube_transcript_api import YouTubeTranscriptApi
        from youtube_transcript_api import _errors as errors
    except ImportError:
        print('ERROR: run  pip install youtube-transcript-api  first')
        return 1

    info = video_info(vid)
    api = YouTubeTranscriptApi()
    try:
        chosen = pick_transcript(api.list(vid), [l.strip() for l in args.lang.split(',') if l.strip()])
        if chosen is None:
            print(f'NO CAPTIONS: {vid} has no transcript to fetch')
            return 2
        fetched = chosen.fetch()
    except (errors.TranscriptsDisabled, errors.NoTranscriptFound) as e:
        print(f'NO CAPTIONS: {vid} ({type(e).__name__})')
        return 2
    except (errors.RequestBlocked, errors.IpBlocked) as e:
        print(f'BLOCKED: YouTube refused the request from this network ({type(e).__name__}); try again later or from the PC')
        return 3
    except errors.CouldNotRetrieveTranscript as e:
        reason = str(e).strip().splitlines()
        print(f'ERROR: {type(e).__name__}: {reason[-1] if reason else ""}'.rstrip(': '))
        return 1

    snippets = list(fetched)
    paras = paragraphs(snippets)
    end = snippets[-1].start + snippets[-1].duration if snippets else 0
    words = sum(len(t.split()) for _, t in paras)
    chars = sum(len(t) for _, t in paras)
    kind = 'auto-made' if chosen.is_generated else 'written'
    title = info['title'] or vid

    out_dir = Path(args.out)
    out_dir.mkdir(parents=True, exist_ok=True)
    path = out_dir / f'{datetime.date.today().isoformat()}_{slug(info["title"])}_{vid}.md'
    lines = [
        f'# {title}',
        '',
        f'- Channel: {info["channel"] or "?"}',
        f'- Link: https://youtu.be/{vid}',
        f'- Captions: {chosen.language} ({chosen.language_code}), {kind}',
        f'- Length: {stamp(end)}, {words} words, {chars} characters',
        f'- Cite a moment as https://youtu.be/{vid}?t=<seconds>',
        '',
        '---',
        '',
    ]
    for start, text in paras:
        wrapped = textwrap.fill(text, width=110, subsequent_indent='  ')
        lines.append(f'[{stamp(start)}] {wrapped}')
        lines.append('')
    path.write_text('\n'.join(lines), encoding='utf-8')

    print(f'SAVED: {path}')
    print(f'{title} | {info["channel"] or "?"} | {stamp(end)} | {words} words, {chars} characters | {chosen.language_code} {kind}')
    return 0


if __name__ == '__main__':
    sys.exit(main())
