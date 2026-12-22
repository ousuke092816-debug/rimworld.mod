using System;
using Inheritance.Core;
using Verse;

namespace Inheritance.Colony
{
    public static class RimWorld17GizmoAndDialogBridge
    {
        // The callback owns the target and must revalidate it at execution time.
        // A null descriptor has no command; a missing callback disables the button.
        public static Command_Action Create(GizmoActionDescriptor descriptor, Action execute)
        {
            if (descriptor == null) return null;
            bool japanese = LanguageDatabase.activeLanguage != null &&
                LanguageDatabase.activeLanguage.folderName != null &&
                LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase);
            Command_Action command = new Command_Action();
            command.defaultLabel = descriptor.Label(japanese);
            command.defaultDesc = descriptor.Tooltip(japanese);
            if (!descriptor.Enabled || execute == null)
            {
                string reason = !descriptor.Enabled ? descriptor.DisabledReason(japanese) :
                    (japanese ? "この操作はまだ利用できません。" : "This action is not available yet.");
                command.Disable(reason);
                command.action = delegate { };
                return command;
            }

            command.action = delegate
            {
                if (!descriptor.RequiresConfirmation)
                {
                    execute();
                    return;
                }
                if (Find.WindowStack == null || String.IsNullOrWhiteSpace(descriptor.Confirmation(japanese))) return;
                bool accepted = false;
                Action confirm = delegate
                {
                    if (accepted) return;
                    accepted = true;
                    execute();
                };
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(descriptor.Confirmation(japanese), confirm));
            };
            return command;
        }
    }
}
