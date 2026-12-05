# UI design

The product should look like a quiet logistics operations tool: a dark navigation column, a light workspace, and content on white surfaces. The initialization build implements the shell, the home page, the not-found page, and the error page. The other screens in this document are plans.

Bootstrap 5.3.8 is loaded from `wwwroot/lib/bootstrap`. Application colors and page layout live in `wwwroot/app.css` and `Components/Layout/MainLayout.razor.css`.

## Color palette

| Token | Hex | Use |
| --- | --- | --- |
| Background | `#F4F6F8` | Page canvas |
| Surface | `#FFFFFF` | Cards, tables, top bar |
| Sidebar | `#0E1C36` | Navigation column |
| Sidebar hover | `#173056` | Hover and active item |
| Sidebar text | `#D5DEEA` | Navigation label |
| Sidebar muted | `#8EA0B8` | Tagline and footnotes |
| Accent | `#0F766E` | Primary button, active emphasis, links |
| Accent hover | `#0C5F59` | Primary button hover |
| Text | `#122033` | Headings and body |
| Muted text | `#5C6B7A` | Supporting copy |
| Border | `#E3E8EE` | Cards, inputs, row dividers |
| Success | `#157F3D` | Confirmed and resolved |
| Success background | `#E8F6EE` | Success badge fill |
| Warning | `#B45309` | Pending and initialization |
| Warning background | `#FEF3E2` | Warning badge fill |
| Danger | `#B42318` | Failed, rejected, validation |
| Danger background | `#FDECEA` | Danger badge fill |
| Info | `#1D4E89` | Assigned and in review |
| Info background | `#E8F1FB` | Info badge fill |

Shadows are low: `0 1px 2px rgba(16, 24, 40, 0.06)` on cards. Do not use a second accent color for decoration.

## Typography

The font stack is Segoe UI, Helvetica Neue, Arial, sans-serif. No webfont is loaded.

| Use | Size | Weight |
| --- | --- | --- |
| Page title | 1.85 rem | 650 |
| Section title | 1.05 rem | 650 |
| Body | 1 rem | 400 |
| Eyebrow label | 0.78 rem | 700, uppercase, slight tracking |
| Table and badge | 0.75 to 0.9 rem | 650 for badges |

Line length for introductory text stays near 760 pixels. Tables use the body size, not a smaller unreadable size.

## Spacing

The scale is 4, 8, 12, 16, 24, 32, and 48 pixels. Cards use 24 pixels of padding. The workspace content uses 32 pixels on desktop and 16 pixels below 768 pixels. Stack related controls with 16 pixels between them.

## Buttons

- Primary: accent background, white label, 8 pixel radius. One primary action per form.
- Secondary: white background, border `#E3E8EE`, text `#122033`.
- Danger: danger background, used only for cancel or reject.
- Disabled buttons keep their place and do not submit.

Bootstrap's `.btn` and `.btn-primary` are the implementations. Primary is overridden to the accent color.

## Forms

- Labels sit above inputs.
- Inputs are full width inside their column, 40 pixels tall, 1 pixel border, 8 pixel radius.
- Required fields are marked in the label.
- Validation text uses the danger color and appears under the field.
- A form posts once. The submit button disables while the command is running.
- Do not use placeholder text as the only label.

## Tables

- White surface, horizontal borders only, header text in muted color.
- Tracking numbers use a monospaced face so they can be compared.
- The rightmost column holds row actions.
- Empty tables show one sentence and the action that creates the first row.
- Lists page at 20 rows. Filters sit above the table, not inside it.

## Cards

A card is a white surface with a 1 pixel border, 12 pixel radius, and the small shadow. Use cards for a single subject, such as the current assignment or the verification result. Do not nest cards.

## Navigation and sidebar

The sidebar is 260 pixels wide, full height, navy. The brand is the word Consignly plus a short tagline. Navigation items are text links with an 8 pixel hover radius. The active item uses the hover navy and white text.

The top bar is white, 64 pixels tall, with a border underneath. It carries the section name and the current milestone status. Later it can carry the signed-in name and a sign-out action. It should not grow into a second menu.

The shell shows Home only; the implemented registration and lookup are API-only and do not add a consignment form to the UI. Later items, in order: Dashboard, Consignments, My assignments, Disputes, Users. Users is visible to Admin. My assignments is visible to DeliveryAgent. Hidden items are omitted, not disabled.

## Status indicators

Badges are pills. They use the semantic pairs above.

| Status | Badge |
| --- | --- |
| Registered, Assigned | Info |
| AttemptFailed, awaiting confirmation | Warning |
| Delivered, Confirmed, Resolved | Success |
| Disputed, Rejected, Cancelled | Danger |

Do not encode status by color alone. The badge includes the status word.

## Responsive behavior

At 768 pixels and below, the sidebar stacks above the workspace and the footnote is hidden. Tables sit in a horizontal scroll region rather than squeezing columns into unreadability. Forms move to one column. The primary action stays visible at the top of a form on small screens, and again at the end.

## Screens

### 1. Login

**Purpose:** Authenticate a user. **Status:** Planned.

**Components:** Centered card on the light background. No sidebar. Email, password, submit, and a validation summary.

**Actions:** Sign in.

**Permissions:** Anonymous. Authenticated users are sent to the dashboard, or home until the dashboard exists.

### 2. Dashboard

**Purpose:** Show current operational counts. **Status:** Planned.

**Components:** Four count cards and a short list of consignments awaiting confirmation.

**Actions:** Open a count's list.

**Permissions:** Admin, Dispatcher.

### 3. Consignment list

**Purpose:** Find a shipment. **Status:** Planned.

**Components:** Status filter, tracking search, table, pager, create button.

**Actions:** Open a row. Create a consignment.

**Permissions:** Admin and Dispatcher see the full list and the create button. Investigator sees the list without create.

### 4. Create consignment

**Purpose:** Register sender, recipient, and parcel details. **Status:** Planned.

**Components:** Two party field groups, description, declared value, validation, submit.

**Actions:** Save. Cancel back to the list.

**Permissions:** Admin, Dispatcher.

### 5. Consignment details

**Purpose:** Show the shipment and its current state. **Status:** Planned.

**Components:** Summary header with tracking number and status badge. Party card. Active assignment card. Attempt list. Links to evidence, confirmation, disputes, and audit.

**Actions:** Edit details, cancel, assign, open a dispute. Actions appear only when the role and status allow them.

**Permissions:** Admin, Dispatcher, Investigator. DeliveryAgent when the consignment is assigned to them, without edit or cancel.

### 6. Delivery assignment

**Purpose:** Choose an active agent. **Status:** Planned.

**Components:** Agent select limited to active DeliveryAgent users, optional note, current assignment if one exists.

**Actions:** Assign. The previous active assignment is released.

**Permissions:** Admin, Dispatcher.

### 7. Delivery confirmation

**Purpose:** Let a recipient confirm with a token. **Status:** Planned.

**Components:** A standalone page, without the operations sidebar. Token is prefilled from the link. Name and optional note.

**Actions:** Confirm delivery.

**Permissions:** Anyone with the token. The page does not show evidence or the sender's address.

### 8. Evidence viewer

**Purpose:** Show proof attached to attempts. **Status:** Planned.

**Components:** File list and a preview pane for images. PDF files offer download rather than an inline renderer in the first version.

**Actions:** Upload on an attempt the caller owns. Download.

**Permissions:** Callers who can open the consignment. Upload is limited to the assigned agent and Admin.

### 9. Dispute list

**Purpose:** Find open and closed cases. **Status:** Planned.

**Components:** Status filter and a table of reason, tracking number, status, and opened time.

**Actions:** Open a case. Create is available from the consignment as well.

**Permissions:** Admin, Investigator, Dispatcher.

### 10. Dispute investigation

**Purpose:** Decide a case from the evidence already collected. **Status:** Planned.

**Components:** Reason, status, action history, and read-only panels for attempts, evidence, and confirmation. A note form. Resolve and reject.

**Actions:** Add a note, request another attempt, resolve, reject.

**Permissions:** Admin and Investigator can act. Dispatcher can read.

### 11. Audit timeline

**Purpose:** Show the hash chain in order and the verification result. **Status:** Planned.

**Components:** A vertical list of action, actor, time, and shortened hash. A verification banner reports valid or the first broken sequence.

**Actions:** Verify chain.

**Permissions:** Admin, Investigator, and Dispatcher can read. Investigator and Admin can run verification. The verify action is also safe for a dispatcher; the planned API keeps it to Admin and Investigator so the button matches the API.

### 12. User management

**Purpose:** Create users and assign roles. **Status:** Planned.

**Components:** User table, active flag, role checklist, create form.

**Actions:** Create user, activate or deactivate, set roles. Deactivated users cannot receive new assignments.

**Permissions:** Admin.

## What the shell implements now

The running UI has:

- The navy sidebar and white top bar.
- A home page that describes the implemented registration/lookup API and separates remaining planned work from host features that exist.
- Not-found and error pages in the same visual system.
- No tables of sample shipments, no forms that post business data, and no navigation items for unbuilt screens.
