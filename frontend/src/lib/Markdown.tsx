import { Fragment, type ReactNode } from 'react';
import { cn } from './utils';

/**
 * Small, dependency-free Markdown renderer for task descriptions.
 * It builds React nodes directly (never dangerouslySetInnerHTML), supports
 * headings, lists, quotes, fenced code, and inline bold/italic/code/strike/links.
 */

const INLINE_PATTERN = /(\*\*[^*]+\*\*|__[^_]+__|\*[^*\n]+\*|_[^_\n]+_|`[^`\n]+`|~~[^~\n]+~~|\[[^\]]+\]\([^\s)]+\))/g;

function safeHref(href: string): string | null {
  const value = href.trim();
  return /^(https?:\/\/|mailto:)/i.test(value) ? value : null;
}

function renderInline(text: string, keyPrefix: string): ReactNode[] {
  const parts = text.split(INLINE_PATTERN).filter((part) => part !== '');

  return parts.map((part, index) => {
    const key = `${keyPrefix}-${index}`;

    if ((part.startsWith('**') && part.endsWith('**')) || (part.startsWith('__') && part.endsWith('__'))) {
      return <strong key={key}>{part.slice(2, -2)}</strong>;
    }

    if ((part.startsWith('*') && part.endsWith('*')) || (part.startsWith('_') && part.endsWith('_'))) {
      return <em key={key}>{part.slice(1, -1)}</em>;
    }

    if (part.startsWith('`') && part.endsWith('`')) {
      return <code key={key}>{part.slice(1, -1)}</code>;
    }

    if (part.startsWith('~~') && part.endsWith('~~')) {
      return (
        <span key={key} className="line-through opacity-70">
          {part.slice(2, -2)}
        </span>
      );
    }

    const link = /^\[([^\]]+)\]\(([^\s)]+)\)$/.exec(part);
    if (link) {
      const href = safeHref(link[2]);
      if (!href) return <Fragment key={key}>{link[1]}</Fragment>;
      return (
        <a key={key} href={href} target="_blank" rel="noopener noreferrer">
          {link[1]}
        </a>
      );
    }

    return <Fragment key={key}>{part}</Fragment>;
  });
}

interface MarkdownProps {
  content: string;
  className?: string;
}

export function Markdown({ content, className }: MarkdownProps) {
  const blocks: ReactNode[] = [];
  const lines = content.replace(/\r\n/g, '\n').split('\n');

  let index = 0;
  let key = 0;

  while (index < lines.length) {
    const line = lines[index];

    // fenced code block
    if (line.trimStart().startsWith('```')) {
      const code: string[] = [];
      index += 1;
      while (index < lines.length && !lines[index].trimStart().startsWith('```')) {
        code.push(lines[index]);
        index += 1;
      }
      index += 1;
      blocks.push(
        <pre key={`code-${key++}`} className="mb-2 overflow-x-auto rounded-tg bg-hover p-3 text-xs">
          <code>{code.join('\n')}</code>
        </pre>,
      );
      continue;
    }

    // heading
    const heading = /^(#{1,3})\s+(.*)$/.exec(line);
    if (heading) {
      const level = heading[1].length;
      const text = renderInline(heading[2], `h-${key}`);
      blocks.push(
        level === 1 ? (
          <h1 key={`h-${key++}`} className="text-base">
            {text}
          </h1>
        ) : level === 2 ? (
          <h2 key={`h-${key++}`} className="text-sm">
            {text}
          </h2>
        ) : (
          <h3 key={`h-${key++}`} className="text-sm">
            {text}
          </h3>
        ),
      );
      index += 1;
      continue;
    }

    // unordered / task list
    if (/^\s*[-*+]\s+/.test(line)) {
      const items: string[] = [];
      while (index < lines.length && /^\s*[-*+]\s+/.test(lines[index])) {
        items.push(lines[index].replace(/^\s*[-*+]\s+/, ''));
        index += 1;
      }
      blocks.push(
        <ul key={`ul-${key++}`}>
          {items.map((item, i) => (
            <li key={i}>{renderInline(item.replace(/^\[([ xX])\]\s*/, (_m, mark) => (mark === ' ' ? '☐ ' : '☑ ')), `li-${i}`)}</li>
          ))}
        </ul>,
      );
      continue;
    }

    // ordered list
    if (/^\s*\d+\.\s+/.test(line)) {
      const items: string[] = [];
      while (index < lines.length && /^\s*\d+\.\s+/.test(lines[index])) {
        items.push(lines[index].replace(/^\s*\d+\.\s+/, ''));
        index += 1;
      }
      blocks.push(
        <ol key={`ol-${key++}`}>
          {items.map((item, i) => (
            <li key={i}>{renderInline(item, `oli-${i}`)}</li>
          ))}
        </ol>,
      );
      continue;
    }

    // blockquote
    if (/^\s*>\s?/.test(line)) {
      const quoted: string[] = [];
      while (index < lines.length && /^\s*>\s?/.test(lines[index])) {
        quoted.push(lines[index].replace(/^\s*>\s?/, ''));
        index += 1;
      }
      blocks.push(<blockquote key={`bq-${key++}`}>{renderInline(quoted.join(' '), `bq-${key}`)}</blockquote>);
      continue;
    }

    // paragraph
    if (line.trim() === '') {
      index += 1;
      continue;
    }

    const paragraph: string[] = [];
    while (index < lines.length && lines[index].trim() !== '' && !/^\s*([-*+]|\d+\.|>|#{1,3})\s/.test(lines[index])) {
      paragraph.push(lines[index]);
      index += 1;
    }
    blocks.push(<p key={`p-${key++}`}>{renderInline(paragraph.join(' '), `p-${key}`)}</p>);
  }

  return <div className={cn('md-body', className)}>{blocks}</div>;
}
