import { Button, Group, NumberInput, Stack, TextInput } from '@mantine/core';
import type { Schemas } from '@starter/api-client';
import { useState, type FormEvent } from 'react';
import { ErrorAlert } from '../../shared/ui/ErrorAlert';

type Details = Schemas['AddItemRequest'];

interface Props {
  item?: Details;
  submitLabel: string;
  saving: boolean;
  error: unknown;
  autoFocus?: boolean;
  onSubmit: (details: Details) => void;
  onCancel?: () => void;
}

/** Used both to add an item and to change one. */
export function ItemForm({ item, submitLabel, saving, error, autoFocus, onSubmit, onCancel }: Props) {
  const [text, setText] = useState(item?.text ?? '');
  const [note, setNote] = useState(item?.note ?? '');
  const [price, setPrice] = useState<number | string>(item?.targetPrice ?? '');

  const submit = (event: FormEvent) => {
    event.preventDefault();
    onSubmit({ text, note, targetPrice: price === '' ? null : Number(price) });
  };

  return (
    <form
      onSubmit={submit}
      onKeyDown={(event) => {
        if (event.key === 'Escape') onCancel?.();
      }}
    >
      <Stack gap="xs">
        <TextInput
          label="Product name, SKU or link"
          value={text}
          onChange={(e) => setText(e.currentTarget.value)}
          maxLength={2000}
          required
          withAsterisk={false}
          autoFocus={autoFocus}
        />
        <Group align="end" gap="xs">
          <TextInput
            label="Note (optional)"
            value={note}
            onChange={(e) => setNote(e.currentTarget.value)}
            maxLength={1000}
            flex={1}
            miw={180}
          />
          <NumberInput
            label="Target price (optional)"
            value={price}
            onChange={setPrice}
            prefix="$"
            thousandSeparator=","
            decimalScale={2}
            min={0.01}
            max={99_999_999.99}
            allowNegative={false}
            hideControls
            w={180}
          />
        </Group>
        {error != null && <ErrorAlert error={error} />}
        <Group gap="xs">
          <Button type="submit" loading={saving}>
            {submitLabel}
          </Button>
          {onCancel && (
            <Button variant="default" onClick={onCancel}>
              Cancel
            </Button>
          )}
        </Group>
      </Stack>
    </form>
  );
}
