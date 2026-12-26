import { useState, type FormEvent } from "react";
import { Plus } from "lucide-react";

import Button from "../ui/Button";
import Input from "../ui/Input";
import { isValidWorkspaceName } from "./workspaceName";

interface WorkspaceCreateFormProps {
  saving: boolean;
  onCreate: (name: string) => Promise<boolean>;
}

export default function WorkspaceCreateForm({
  saving,
  onCreate,
}: WorkspaceCreateFormProps) {
  const [name, setName] = useState("");

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (saving || !isValidWorkspaceName(name)) {
      return;
    }

    const created = await onCreate(name);

    if (created) {
      setName("");
    }
  }

  return (
    <section className="workspace-create nf-surface space-y-4 p-5">
      <h2 className="nf-text-primary text-lg font-semibold">
        Create Workspace
      </h2>

      <form
        onSubmit={(event) => void handleSubmit(event)}
        className="flex flex-col gap-3 sm:flex-row sm:items-end"
      >
        <div className="flex-1">
          <Input
            label="Workspace name"
            maxLength={120}
            value={name}
            disabled={saving}
            onChange={(event) => setName(event.target.value)}
            placeholder="Example: Engineering"
            required
          />
        </div>

        <Button
          type="submit"
          icon={<Plus size={16} />}
          loading={saving}
          disabled={saving || !isValidWorkspaceName(name)}
        >
          Create
        </Button>
      </form>
    </section>
  );
}
