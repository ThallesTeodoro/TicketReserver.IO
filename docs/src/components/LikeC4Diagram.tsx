import React from 'react';
import { LikeC4View as LikeC4ReactView, type LikeC4ViewId } from 'likec4:react';

export interface LikeC4DiagramProps {
  viewId: string;
  height?: number;
}

export default function LikeC4Diagram({ viewId, height = 560 }: LikeC4DiagramProps) {
  const [colorScheme, setColorScheme] = React.useState<'light' | 'dark'>('dark');

  React.useEffect(() => {
    const updateTheme = () => {
      const theme = document.documentElement.dataset.theme;
      setColorScheme(theme === 'light' ? 'light' : 'dark');
    };
    updateTheme();
    const observer = new MutationObserver(updateTheme);
    observer.observe(document.documentElement, {
      attributes: true,
      attributeFilter: ['data-theme'],
    });
    return () => observer.disconnect();
  }, []);

  return (
    <div
      className="likec4-embed-container"
      style={{
        height: `${height}px`,
        width: '100%',
        borderRadius: '10px',
        overflow: 'hidden',
        border: '1px solid var(--sl-color-gray-5)',
      }}
    >
      <LikeC4ReactView
        viewId={viewId as LikeC4ViewId}
        colorScheme={colorScheme}
        pannable
        zoomable
        controls
        showNavigationButtons
        enableElementDetails
        enableRelationshipDetails
        keepAspectRatio={false}
        style={{ width: '100%', height: '100%' }}
      />
    </div>
  );
}
