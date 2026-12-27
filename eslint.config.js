import reactHooks from 'eslint-plugin-react-hooks';
import tseslint from 'typescript-eslint';

export default tseslint.config(
  { ignores: ['**/dist', '**/playwright-report', '**/test-results', '**/schema.d.ts'] },
  ...tseslint.configs.recommended,
  reactHooks.configs.flat.recommended,
  {
    rules: {
      'no-restricted-imports': [
        'error',
        {
          patterns: [
            { group: ['**/libs/**', '**/apps/**'], message: 'Import a library by its package name, e.g. @starter/api-client.' },
          ],
        },
      ],
    },
  },
);
